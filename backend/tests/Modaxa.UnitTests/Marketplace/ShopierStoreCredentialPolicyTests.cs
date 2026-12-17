using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Integrations.Marketplace;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class ShopierStoreCredentialPolicyTests
{
    private static (Store Store, StoreCredential Credential) Valid()
    {
        var workspaceId = Guid.NewGuid();
        var storeId = Guid.NewGuid();
        return (
            new Store
            {
                Id = storeId,
                WorkspaceId = workspaceId,
                Provider = MarketplaceProvider.Shopier,
                Status = StoreStatus.Connected,
                IsActive = true
            },
            new StoreCredential
            {
                WorkspaceId = workspaceId,
                StoreId = storeId,
                EncryptedAccessToken = "encrypted-payload",
                TokenType = "Bearer",
                AccessTokenExpiresAt = DateTimeOffset.UtcNow.AddHours(1)
            });
    }

    [Fact]
    public void ConnectedStoreWithOwnValidCredential_IsAccepted()
    {
        var (store, credential) = Valid();
        ShopierStoreCredentialPolicy.EnsureValid(
            store, credential, DateTimeOffset.UtcNow);
    }

    [Fact]
    public void CredentialFromDifferentStore_IsRejected()
    {
        var (store, credential) = Valid();
        credential.StoreId = Guid.NewGuid();
        Assert.Throws<BusinessRuleException>(() =>
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void CredentialFromDifferentWorkspace_IsRejected()
    {
        var (store, credential) = Valid();
        credential.WorkspaceId = Guid.NewGuid();
        Assert.Throws<BusinessRuleException>(() =>
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ExpiredAccessToken_IsRejected()
    {
        var (store, credential) = Valid();
        credential.AccessTokenExpiresAt = DateTimeOffset.UtcNow.AddSeconds(10);
        Assert.Throws<BusinessRuleException>(() =>
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void MissingExpiry_IsRejected()
    {
        var (store, credential) = Valid();
        credential.AccessTokenExpiresAt = null;
        Assert.Throws<BusinessRuleException>(() =>
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void DisconnectedStore_IsRejected()
    {
        var (store, credential) = Valid();
        store.Status = StoreStatus.Disconnected;
        Assert.Throws<BusinessRuleException>(() =>
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void OtherMarketplace_IsRejected()
    {
        var (store, credential) = Valid();
        store.Provider = MarketplaceProvider.Trendyol;
        Assert.Throws<BusinessRuleException>(() =>
            ShopierStoreCredentialPolicy.EnsureValid(
                store, credential, DateTimeOffset.UtcNow));
    }
}
