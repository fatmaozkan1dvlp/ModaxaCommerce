using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Security;
using Modaxa.Domain.Enums;

namespace Modaxa.Infrastructure.Integrations.Marketplace;

/// <summary>
/// Fail-closed Shopier adapter until the developer app is registered and the
/// currently approved endpoint/parameter/response contracts are implemented.
/// The orchestration can be tested against a fake IMarketplaceOAuthGateway.
/// </summary>
public sealed class ShopierOAuthGateway : IMarketplaceOAuthGateway
{
    public MarketplaceProvider Provider => MarketplaceProvider.Shopier;

    public bool IsConfigured => false;

    public Uri CreateAuthorizationUri(string state) =>
        throw NotConfigured();

    public Task<OAuthCredentialGrant> ExchangeCodeAsync(
        string code, CancellationToken cancellationToken = default) =>
        Task.FromException<OAuthCredentialGrant>(NotConfigured());

    public Task<string> GetVerifiedSellerIdAsync(
        string accessToken, CancellationToken cancellationToken = default) =>
        Task.FromException<string>(NotConfigured());

    public Task<OAuthCredentialGrant> RefreshAsync(
        string refreshToken, CancellationToken cancellationToken = default) =>
        Task.FromException<OAuthCredentialGrant>(NotConfigured());

    private static NotSupportedException NotConfigured() => new(
        "Shopier OAuth gateway requires a registered developer application " +
        "and verification of official authorization, token and seller APIs.");
}
