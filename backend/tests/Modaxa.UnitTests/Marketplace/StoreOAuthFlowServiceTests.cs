using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Security;
using Modaxa.Application.Services;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class StoreOAuthFlowServiceTests
{
    private sealed class FakeStates : IStoreOAuthStateService
    {
        public int Begins { get; private set; }
        public int Consumes { get; private set; }
        private bool _used;

        public Task<OAuthStateTicket> BeginAsync(
            Guid workspaceId, Guid storeId, Guid userId,
            MarketplaceProvider provider, CancellationToken cancellationToken = default)
        {
            Begins++;
            return Task.FromResult(
                new OAuthStateTicket("test-state", DateTimeOffset.UtcNow.AddMinutes(10)));
        }

        public Task<OAuthStateContext> ConsumeAsync(
            string state, MarketplaceProvider provider,
            CancellationToken cancellationToken = default)
        {
            Consumes++;
            if (_used || state != "test-state")
                throw new BusinessRuleException("State already consumed.");

            _used = true;
            return Task.FromResult(new OAuthStateContext(
                Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Guid.Parse("33333333-3333-3333-3333-333333333333"),
                provider));
        }
    }

    private sealed class FakeWriter : IStoreOAuthCredentialWriter
    {
        public int Saves { get; private set; }
        public Guid LastStoreId { get; private set; }
        public string? LastSeller { get; private set; }

        public Task StoreVerifiedGrantAsync(
            Guid workspaceId, Guid storeId, MarketplaceProvider provider,
            string verifiedExternalStoreId, OAuthCredentialGrant grant,
            CancellationToken cancellationToken = default)
        {
            Saves++;
            LastStoreId = storeId;
            LastSeller = verifiedExternalStoreId;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeGateway : IMarketplaceOAuthGateway
    {
        public MarketplaceProvider Provider => MarketplaceProvider.Shopier;
        public bool IsConfigured { get; set; } = true;
        public bool ReturnSeller { get; set; } = true;
        public bool ExchangeCalled { get; private set; }
        public bool SellerLookupCalled { get; private set; }

        public Uri CreateAuthorizationUri(string state) =>
            new("https://oauth.example.test/authorize?state=" +
                Uri.EscapeDataString(state));

        public Task<OAuthCredentialGrant> ExchangeCodeAsync(
            string code, CancellationToken cancellationToken = default)
        {
            ExchangeCalled = true;
            return Task.FromResult(new OAuthCredentialGrant(
                "short-lived-access", "rotating-refresh",
                DateTimeOffset.UtcNow.AddMinutes(30),
                DateTimeOffset.UtcNow.AddDays(30),
                "products.read", "Bearer"));
        }

        public Task<string> GetVerifiedSellerIdAsync(
            string accessToken, CancellationToken cancellationToken = default)
        {
            SellerLookupCalled = true;
            return Task.FromResult(ReturnSeller ? "verified-seller-123" : "");
        }

        public Task<OAuthCredentialGrant> RefreshAsync(
            string refreshToken, CancellationToken cancellationToken = default) =>
            ExchangeCodeAsync("refresh-test", cancellationToken);
    }

    [Fact]
    public async Task Begin_FailsClosedWhenAppIsUnconfigured()
    {
        var states = new FakeStates();
        var gateway = new FakeGateway { IsConfigured = false };
        var service = new StoreOAuthFlowService(
            states, new FakeWriter(), new[] { gateway });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.BeginAsync(Guid.NewGuid(), Guid.NewGuid(),
                Guid.NewGuid(), MarketplaceProvider.Shopier,
                TestContext.Current.CancellationToken));

        Assert.Equal(0, states.Begins);
    }

    [Fact]
    public async Task Begin_UsesFreshStoreScopedState()
    {
        var states = new FakeStates();
        var service = new StoreOAuthFlowService(
            states, new FakeWriter(), new[] { new FakeGateway() });

        var url = await service.BeginAsync(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            MarketplaceProvider.Shopier,
            TestContext.Current.CancellationToken);

        Assert.Equal("https", url.Scheme);
        Assert.Contains("state=test-state", url.Query);
        Assert.Equal(1, states.Begins);
    }

    [Fact]
    public async Task Callback_PersistsOnlyAfterVerifiedSellerLookup()
    {
        var states = new FakeStates();
        var writer = new FakeWriter();
        var gateway = new FakeGateway();
        var service = new StoreOAuthFlowService(
            states, writer, new[] { gateway });

        var result = await service.CompleteAsync(
            MarketplaceProvider.Shopier, "test-state", "authorization-code",
            null, TestContext.Current.CancellationToken);

        Assert.True(result.Connected);
        Assert.Equal(1, writer.Saves);
        Assert.Equal("verified-seller-123", writer.LastSeller);
        Assert.True(gateway.ExchangeCalled);
        Assert.True(gateway.SellerLookupCalled);
        Assert.Equal(1, states.Consumes);
    }

    [Fact]
    public async Task DeniedCallback_ConsumesStateWithoutExchangingCode()
    {
        var states = new FakeStates();
        var writer = new FakeWriter();
        var gateway = new FakeGateway();
        var service = new StoreOAuthFlowService(
            states, writer, new[] { gateway });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CompleteAsync(
                MarketplaceProvider.Shopier, "test-state", null,
                "access_denied", TestContext.Current.CancellationToken));

        Assert.Equal(1, states.Consumes);
        Assert.Equal(0, writer.Saves);
        Assert.False(gateway.ExchangeCalled);
    }

    [Fact]
    public async Task MissingCode_ConsumesStateWithoutSavingToken()
    {
        var states = new FakeStates();
        var writer = new FakeWriter();
        var gateway = new FakeGateway();
        var service = new StoreOAuthFlowService(
            states, writer, new[] { gateway });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CompleteAsync(
                MarketplaceProvider.Shopier, "test-state", null, null,
                TestContext.Current.CancellationToken));

        Assert.Equal(0, writer.Saves);
        Assert.False(gateway.ExchangeCalled);
    }

    [Fact]
    public async Task UnverifiedSeller_NeverPersistsToken()
    {
        var states = new FakeStates();
        var writer = new FakeWriter();
        var gateway = new FakeGateway { ReturnSeller = false };
        var service = new StoreOAuthFlowService(
            states, writer, new[] { gateway });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CompleteAsync(
                MarketplaceProvider.Shopier, "test-state", "auth-code",
                null, TestContext.Current.CancellationToken));

        Assert.Equal(0, writer.Saves);
        Assert.Equal(1, states.Consumes);
    }

    [Fact]
    public async Task Replay_IsRejectedWithoutSecondTokenWrite()
    {
        var states = new FakeStates();
        var writer = new FakeWriter();
        var gateway = new FakeGateway();
        var service = new StoreOAuthFlowService(
            states, writer, new[] { gateway });

        await service.CompleteAsync(
            MarketplaceProvider.Shopier, "test-state", "auth-code",
            null, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CompleteAsync(
                MarketplaceProvider.Shopier, "test-state", "auth-code",
                null, TestContext.Current.CancellationToken));

        Assert.Equal(1, writer.Saves);
    }
}
