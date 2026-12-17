using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Enums;

namespace Modaxa.Application.Interfaces.Security;

/// <summary>
/// Used only after an OAuth callback verifies the seller identity against
/// the authenticated marketplace API; not a user-facing token import endpoint.
/// </summary>
public interface IStoreOAuthCredentialWriter
{
    Task StoreVerifiedGrantAsync(
        Guid workspaceId,
        Guid storeId,
        MarketplaceProvider provider,
        string verifiedExternalStoreId,
        OAuthCredentialGrant grant,
        CancellationToken cancellationToken = default);
}
