using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Enums;

namespace Modaxa.Application.Interfaces.Security;

/// <summary>
/// Provider adapter contract. Remote OAuth wire formats and URLs belong to the
/// provider-specific implementation and must come from approved documentation.
/// </summary>
public interface IMarketplaceOAuthGateway
{
    MarketplaceProvider Provider { get; }
    bool IsConfigured { get; }

    Uri CreateAuthorizationUri(string state);

    Task<OAuthCredentialGrant> ExchangeCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Must verify account ownership by calling the provider with THIS
    /// freshly obtained access token, not a global PAT or untrusted callback data.
    /// </summary>
    Task<string> GetVerifiedSellerIdAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<OAuthCredentialGrant> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}
