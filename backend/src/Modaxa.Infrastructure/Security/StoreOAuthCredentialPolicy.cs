using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Infrastructure.Security;

/// <summary>
/// Validates a verified seller grant BEFORE encrypted persistence.
/// This does not independently verify the remote seller: that is the
/// responsibility of the OAuth callback's authenticated owner lookup.
/// </summary>
public static class StoreOAuthCredentialPolicy
{
    public static void EnsureValid(
        Store store,
        Guid workspaceId,
        Guid storeId,
        MarketplaceProvider provider,
        string externalStoreId,
        OAuthCredentialGrant grant,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(grant);

        if (workspaceId == Guid.Empty ||
            storeId == Guid.Empty ||
            store.WorkspaceId != workspaceId ||
            store.Id != storeId ||
            store.Provider != provider ||
            !store.IsActive)
            throw new BusinessRuleException("Store identity mismatch.");

        if (string.IsNullOrWhiteSpace(externalStoreId) ||
            externalStoreId.Trim().Length > 150 ||
            (store.ExternalStoreId is not null &&
             !string.Equals(store.ExternalStoreId, externalStoreId.Trim(),
                StringComparison.Ordinal)))
            throw new BusinessRuleException("Remote seller identity mismatch.");

        if (string.IsNullOrWhiteSpace(grant.AccessToken) ||
            string.IsNullOrWhiteSpace(grant.RefreshToken) ||
            grant.AccessToken.IndexOfAny(new[] { '\r', '\n' }) >= 0 ||
            grant.RefreshToken.IndexOfAny(new[] { '\r', '\n' }) >= 0 ||
            !string.Equals(grant.TokenType, "Bearer",
                StringComparison.OrdinalIgnoreCase) ||
            grant.AccessTokenExpiresAt <= now.AddSeconds(60) ||
            (grant.RefreshTokenExpiresAt.HasValue &&
             grant.RefreshTokenExpiresAt <= now) ||
            (grant.Scope?.Length ?? 0) > 2000)
            throw new BusinessRuleException("Invalid or expired OAuth grant.");
    }
}
