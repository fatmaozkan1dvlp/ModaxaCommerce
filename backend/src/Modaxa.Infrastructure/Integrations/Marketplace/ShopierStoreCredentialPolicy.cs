using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Infrastructure.Integrations.Marketplace;

public static class ShopierStoreCredentialPolicy
{
    public static void EnsureValid(
        Store store,
        StoreCredential credential,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(credential);

        if (!store.IsActive ||
            store.Provider != MarketplaceProvider.Shopier ||
            store.Status != StoreStatus.Connected ||
            store.WorkspaceId != credential.WorkspaceId ||
            store.Id != credential.StoreId ||
            string.IsNullOrWhiteSpace(credential.EncryptedAccessToken) ||
            !string.Equals(credential.TokenType, "Bearer",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException(
                "This store does not have valid OAuth credentials.");
        }

        // Refresh is not yet implemented. Never send an expired token or
        // quietly switch to a global PAT if a store credential is present.
        if (!credential.AccessTokenExpiresAt.HasValue ||
            credential.AccessTokenExpiresAt.Value <= utcNow.AddSeconds(60))
        {
            throw new BusinessRuleException(
                "Store access token is expired or lacks an expiry time; reconnect or refresh.");
        }
    }
}
