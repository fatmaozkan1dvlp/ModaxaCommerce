using Modaxa.Domain.Enums;

namespace Modaxa.Application.Interfaces.Services;

/// <summary>
/// Authorization URL is returned to authenticated callers. Callback receipt
/// requires a fresh, single-use state and an authenticated provider exchange.
/// </summary>
public interface IStoreOAuthFlowService
{
    Task<Uri> BeginAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        MarketplaceProvider provider,
        CancellationToken cancellationToken = default);

    Task<OAuthConnectionResult> CompleteAsync(
        MarketplaceProvider provider,
        string state,
        string? code,
        string? error,
        CancellationToken cancellationToken = default);
}

public sealed record OAuthConnectionResult(
    Guid WorkspaceId,
    Guid StoreId,
    MarketplaceProvider Provider,
    bool Connected);
