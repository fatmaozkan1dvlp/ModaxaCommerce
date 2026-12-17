using Modaxa.Application.Interfaces.Security;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Application.Services;

/// <summary>
/// Platform-neutral, testable OAuth orchestration. This does not expose any
/// live HTTP routes until the provider adapter is configured and verified.
/// </summary>
public sealed class StoreOAuthFlowService(
    IStoreOAuthStateService states,
    IStoreOAuthCredentialWriter credentials,
    IEnumerable<IMarketplaceOAuthGateway> gateways)
    : IStoreOAuthFlowService
{
    public async Task<Uri> BeginAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        MarketplaceProvider provider,
        CancellationToken cancellationToken = default)
    {
        var gateway = GetGateway(provider);

        // Do not create disposable state entries or return an unusable
        // authorization URL when this app has not been registered.
        if (!gateway.IsConfigured)
            throw new BusinessRuleException(
                "Marketplace OAuth is not configured for this application.");

        var ticket = await states.BeginAsync(
            workspaceId, storeId, userId, provider, cancellationToken);

        var uri = gateway.CreateAuthorizationUri(ticket.State);
        if (!uri.IsAbsoluteUri ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new BusinessRuleException(
                "Marketplace authorization URI must be an absolute HTTPS URL.");
        }

        return uri;
    }

    public async Task<OAuthConnectionResult> CompleteAsync(
        MarketplaceProvider provider,
        string state,
        string? code,
        string? error,
        CancellationToken cancellationToken = default)
    {
        var gateway = GetGateway(provider);

        // Always consume the state, even on explicit seller denial.
        // A denied callback must not leave a reusable authorization state.
        var context = await states.ConsumeAsync(
            state, provider, cancellationToken);

        if (!string.IsNullOrWhiteSpace(error))
            throw new BusinessRuleException(
                "Marketplace authorization was denied or failed.");

        if (string.IsNullOrWhiteSpace(code) ||
            code.Length > 2048 ||
            code.Any(char.IsControl))
        {
            throw new BusinessRuleException(
                "Marketplace did not return a valid authorization code.");
        }

        if (!gateway.IsConfigured)
            throw new BusinessRuleException(
                "Marketplace OAuth is not configured for this application.");

        // Code and tokens never enter logs, route results or database job payloads.
        var grant = await gateway.ExchangeCodeAsync(
            code, cancellationToken);

        if (string.IsNullOrWhiteSpace(grant.AccessToken))
            throw new BusinessRuleException(
                "OAuth token response was invalid.");

        var sellerId = await gateway.GetVerifiedSellerIdAsync(
            grant.AccessToken, cancellationToken);

        if (string.IsNullOrWhiteSpace(sellerId))
            throw new BusinessRuleException(
                "Marketplace seller identity could not be verified.");

        // Persist only after the authenticated seller lookup succeeds.
        await credentials.StoreVerifiedGrantAsync(
            context.WorkspaceId,
            context.StoreId,
            context.Provider,
            sellerId,
            grant,
            cancellationToken);

        return new OAuthConnectionResult(
            context.WorkspaceId,
            context.StoreId,
            context.Provider,
            Connected: true);
    }

    private IMarketplaceOAuthGateway GetGateway(MarketplaceProvider provider)
    {
        var matches = gateways.Where(x => x.Provider == provider).ToArray();
        if (matches.Length != 1)
            throw new BusinessRuleException(
                "OAuth gateway is not available for the requested marketplace.");

        return matches[0];
    }
}
