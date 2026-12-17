using Microsoft.EntityFrameworkCore;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Services;
using Modaxa.Domain.Enums;
using Modaxa.Infrastructure.Persistence;

namespace Modaxa.Infrastructure.Services;

/// <summary>
/// SQL-backed ownership and terminal state transitions. This service does
/// not call a marketplace and is not invoked by a background worker yet.
/// Unknown/expired operations are quarantined, never automatically retried.
/// </summary>
public sealed class PublishJobLifecycleService(AppDbContext db)
    : IPublishJobLifecycleService
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);

    public async Task<PublishJobClaim?> TryClaimNextAsync(
        CancellationToken cancellationToken = default)
    {
        // Query is intentionally scoped to pending listings in connected,
        // active stores. The actual update has a separate atomic WHERE guard.
        var candidates = await db.PublishJobs.AsNoTracking()
            .Where(x =>
                x.Status == PublishJobStatus.Queued &&
                x.Listing.Status == ProductListingStatus.Pending &&
                x.Listing.Store.Status == StoreStatus.Connected &&
                x.Listing.Store.IsActive &&
                x.Listing.Store.Workspace.IsActive)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.WorkspaceId, x.StoreId, x.ProductId,
                x.ProductListingId
            })
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var now = DateTimeOffset.UtcNow;
            var expires = now.Add(LeaseDuration);
            var leaseId = Guid.NewGuid();

            await using var transaction = await db.Database
                .BeginTransactionAsync(cancellationToken);

            // Atomic compare-and-set ensures only one worker claims a job.
            var jobUpdated = await db.PublishJobs
                .Where(x => x.Id == candidate.Id &&
                    x.WorkspaceId == candidate.WorkspaceId &&
                    x.Status == PublishJobStatus.Queued)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, PublishJobStatus.Processing)
                    .SetProperty(x => x.LeaseId, leaseId)
                    .SetProperty(x => x.LeaseExpiresAt, expires)
                    .SetProperty(x => x.StartedAt, now)
                    .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                    .SetProperty(x => x.UpdatedAt, now.UtcDateTime),
                    cancellationToken);

            if (jobUpdated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                continue;
            }

            var listingUpdated = await db.ProductListings
                .Where(x => x.Id == candidate.ProductListingId &&
                    x.WorkspaceId == candidate.WorkspaceId &&
                    x.StoreId == candidate.StoreId &&
                    x.ProductId == candidate.ProductId &&
                    x.Status == ProductListingStatus.Pending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, ProductListingStatus.Publishing)
                    .SetProperty(x => x.UpdatedAt, now.UtcDateTime),
                    cancellationToken);

            if (listingUpdated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                continue;
            }

            await transaction.CommitAsync(cancellationToken);

            return new PublishJobClaim(
                candidate.Id,
                candidate.WorkspaceId,
                candidate.StoreId,
                candidate.ProductId,
                candidate.ProductListingId,
                leaseId,
                expires);
        }

        return null;
    }

    public async Task<bool> CompleteClaimAsync(
        Guid jobId,
        Guid leaseId,
        MarketplacePublishResultDto result,
        CancellationToken cancellationToken = default)
    {
        if (jobId == Guid.Empty || leaseId == Guid.Empty)
            throw new ArgumentException("Job and lease IDs are required.");

        var resolution = PublishJobLifecyclePolicy.Resolve(result);
        var now = DateTimeOffset.UtcNow;

        // Tracked entity reads are deliberately avoided because all updates
        // use conditional SQL and must not overwrite a concurrently cancelled job.
        var job = await db.PublishJobs.AsNoTracking()
            .Where(x => x.Id == jobId &&
                x.Status == PublishJobStatus.Processing &&
                x.LeaseId == leaseId &&
                x.LeaseExpiresAt > now)
            .Select(x => new { x.Id, x.WorkspaceId, x.StoreId,
                x.ProductId, x.ProductListingId })
            .SingleOrDefaultAsync(cancellationToken);

        if (job is null) return false;

        await using var transaction = await db.Database
            .BeginTransactionAsync(cancellationToken);

        var affected = await db.PublishJobs
            .Where(x => x.Id == jobId &&
                x.Status == PublishJobStatus.Processing &&
                x.LeaseId == leaseId &&
                x.LeaseExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, resolution.JobStatus)
                .SetProperty(x => x.FinishedAt, now)
                .SetProperty(x => x.LeaseId, (Guid?)null)
                .SetProperty(x => x.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(x => x.RemoteProductId, resolution.RemoteProductId)
                .SetProperty(x => x.LastErrorCode, resolution.ErrorCode)
                .SetProperty(x => x.LastErrorMessage, resolution.ErrorMessage)
                .SetProperty(x => x.UpdatedAt, now.UtcDateTime),
                cancellationToken);

        if (affected != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var listingAffected = await db.ProductListings
            .Where(x => x.WorkspaceId == job.WorkspaceId &&
                x.StoreId == job.StoreId &&
                x.ProductId == job.ProductId &&
                x.Id == job.ProductListingId &&
                x.Status == ProductListingStatus.Publishing)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, resolution.ListingStatus)
                .SetProperty(x => x.ExternalProductId, resolution.RemoteProductId)
                .SetProperty(x => x.ExternalProductUrl, resolution.RemoteProductUrl)
                .SetProperty(x => x.PublishedAt,
                    resolution.JobStatus == PublishJobStatus.Completed
                        ? now : (DateTimeOffset?)null)
                .SetProperty(x => x.LastPublishError, resolution.ErrorMessage)
                .SetProperty(x => x.UpdatedAt, now.UtcDateTime),
                cancellationToken);

        if (listingAffected != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<int> QuarantineExpiredClaimsAsync(
        int maxCount = 100,
        CancellationToken cancellationToken = default)
    {
        if (maxCount is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(maxCount));

        var now = DateTimeOffset.UtcNow;
        var staleIds = await db.PublishJobs.AsNoTracking()
            .Where(x => x.Status == PublishJobStatus.Processing &&
                x.LeaseExpiresAt != null && x.LeaseExpiresAt <= now)
            .OrderBy(x => x.LeaseExpiresAt)
            .Select(x => x.Id)
            .Take(maxCount)
            .ToListAsync(cancellationToken);

        var quarantined = 0;

        foreach (var id in staleIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var transaction = await db.Database
                .BeginTransactionAsync(cancellationToken);

            var job = await db.PublishJobs.AsNoTracking()
                .Where(x => x.Id == id &&
                    x.Status == PublishJobStatus.Processing &&
                    x.LeaseExpiresAt <= now)
                .Select(x => new
                {
                    x.WorkspaceId, x.StoreId, x.ProductId, x.ProductListingId
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (job is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                continue;
            }

            var updated = await db.PublishJobs
                .Where(x => x.Id == id &&
                    x.Status == PublishJobStatus.Processing &&
                    x.LeaseExpiresAt <= now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, PublishJobStatus.RequiresReview)
                    .SetProperty(x => x.LeaseId, (Guid?)null)
                    .SetProperty(x => x.LeaseExpiresAt, (DateTimeOffset?)null)
                    .SetProperty(x => x.FinishedAt, now)
                    .SetProperty(x => x.LastErrorCode, "LEASE_EXPIRED")
                    .SetProperty(x => x.LastErrorMessage,
                        "Worker lease expired. Verify remote state; do not retry.")
                    .SetProperty(x => x.UpdatedAt, now.UtcDateTime),
                    cancellationToken);

            if (updated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                continue;
            }

            var listingUpdated = await db.ProductListings
                .Where(x => x.Id == job.ProductListingId &&
                    x.WorkspaceId == job.WorkspaceId &&
                    x.StoreId == job.StoreId &&
                    x.ProductId == job.ProductId &&
                    x.Status == ProductListingStatus.Publishing)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, ProductListingStatus.RequiresReview)
                    .SetProperty(x => x.LastPublishError,
                        "Worker timeout; remote result is unknown.")
                    .SetProperty(x => x.UpdatedAt, now.UtcDateTime),
                    cancellationToken);

            if (listingUpdated != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                continue;
            }

            await transaction.CommitAsync(cancellationToken);
            quarantined++;
        }

        return quarantined;
    }
}
