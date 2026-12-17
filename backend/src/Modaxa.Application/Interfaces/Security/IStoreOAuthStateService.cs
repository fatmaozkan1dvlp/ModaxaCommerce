using Modaxa.Domain.Enums;

namespace Modaxa.Application.Interfaces.Security;

public sealed record OAuthStateTicket(
    string State,
    DateTimeOffset ExpiresAt);

public sealed record OAuthStateContext(
    Guid WorkspaceId,
    Guid StoreId,
    Guid UserId,
    MarketplaceProvider Provider);

/// <summary>
/// Internal OAuth initiation and one-time callback state validation.
/// The public callback must perform token exchange and verified seller lookup
/// separately; neither is currently enabled.
/// </summary>
public interface IStoreOAuthStateService
{
    Task<OAuthStateTicket> BeginAsync(
        Guid workspaceId,
        Guid storeId,
        Guid userId,
        MarketplaceProvider provider,
        CancellationToken cancellationToken = default);

    Task<OAuthStateContext> ConsumeAsync(
        string state,
        MarketplaceProvider provider,
        CancellationToken cancellationToken = default);
}
