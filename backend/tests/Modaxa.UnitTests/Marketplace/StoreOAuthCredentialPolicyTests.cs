using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Security;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class StoreOAuthCredentialPolicyTests
{
    private static (Store Store, OAuthCredentialGrant Grant) Valid()
    {
        var now = DateTimeOffset.UtcNow;
        return (
            new Store
            {
                Id = Guid.NewGuid(),
                WorkspaceId = Guid.NewGuid(),
                Provider = MarketplaceProvider.Shopier,
                IsActive = true
            },
            new OAuthCredentialGrant(
                "access-token", "refresh-token",
                now.AddHours(1), now.AddDays(10), "products.read products.write"));
    }

    [Fact]
    public void VerifiedSellerAndValidGrant_AreAccepted()
    {
        var (store, grant) = Valid();
        StoreOAuthCredentialPolicy.EnsureValid(
            store, store.WorkspaceId, store.Id, store.Provider,
            "shopier-seller-123", grant, DateTimeOffset.UtcNow);
    }

    [Fact]
    public void PreviouslyLinkedDifferentSeller_IsRejected()
    {
        var (store, grant) = Valid();
        store.ExternalStoreId = "seller-A";
        Assert.Throws<BusinessRuleException>(() =>
            StoreOAuthCredentialPolicy.EnsureValid(
                store, store.WorkspaceId, store.Id, store.Provider,
                "seller-B", grant, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void WrongWorkspace_IsRejected()
    {
        var (store, grant) = Valid();
        Assert.Throws<BusinessRuleException>(() =>
            StoreOAuthCredentialPolicy.EnsureValid(
                store, Guid.NewGuid(), store.Id, store.Provider,
                "seller-1", grant, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ExpiredAccessToken_IsRejected()
    {
        var (store, grant) = Valid();
        grant = grant with { AccessTokenExpiresAt = DateTimeOffset.UtcNow };
        Assert.Throws<BusinessRuleException>(() =>
            StoreOAuthCredentialPolicy.EnsureValid(
                store, store.WorkspaceId, store.Id, store.Provider,
                "seller-1", grant, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void MissingRefreshToken_IsRejected()
    {
        var (store, grant) = Valid();
        grant = grant with { RefreshToken = "" };
        Assert.Throws<BusinessRuleException>(() =>
            StoreOAuthCredentialPolicy.EnsureValid(
                store, store.WorkspaceId, store.Id, store.Provider,
                "seller-1", grant, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void RevokedStore_IsRejected()
    {
        var (store, grant) = Valid();
        store.IsActive = false;
        Assert.Throws<BusinessRuleException>(() =>
            StoreOAuthCredentialPolicy.EnsureValid(
                store, store.WorkspaceId, store.Id, store.Provider,
                "seller-1", grant, DateTimeOffset.UtcNow));
    }
}
