using Modaxa.Application.DTOs.Marketplace;

namespace Modaxa.Application.Interfaces.Services;

/// <summary>
/// Internal-only durable lifecycle coordinator. No public HTTP routes
/// are exposed for taking ownership or completing a remote create.
/// </summary>
public interface IPublishJobLifecycleService
{
    Task<PublishJobClaim?> TryClaimNextAsync(
        CancellationToken cancellationToken = default);

    Task<bool> CompleteClaimAsync(
        Guid jobId,
        Guid leaseId,
        MarketplacePublishResultDto result,
        CancellationToken cancellationToken = default);

    Task<int> QuarantineExpiredClaimsAsync(
        int maxCount = 100,
        CancellationToken cancellationToken = default);
}

public sealed record PublishJobClaim(
    Guid JobId,
    Guid WorkspaceId,
    Guid StoreId,
    Guid ProductId,
    Guid ListingId,
    Guid LeaseId,
    DateTimeOffset LeaseExpiresAt);
