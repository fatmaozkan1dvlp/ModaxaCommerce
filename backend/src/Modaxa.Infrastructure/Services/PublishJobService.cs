using Microsoft.EntityFrameworkCore;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Persistence;

namespace Modaxa.Infrastructure.Services;

/// <summary>
/// Persists and reads durable jobs; deliberately does not dispatch remote work.
/// A separate leased worker will be added after approval of per-store OAuth.
/// </summary>
public sealed class PublishJobService(
    AppDbContext db,
    IWorkspaceAuthorizationService authorization,
    IMarketplaceProviderFactory providers) : IPublishJobService
{
    public async Task<PublishJobDto> EnqueueAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        EnqueuePublishJobRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.PublishProducts, cancellationToken);
        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewStores, cancellationToken);

        if (request.ClientRequestId == Guid.Empty ||
            request.ProductId == Guid.Empty ||
            storeId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "A store, product and client request ID are required.");
        }

        var store = await db.Stores.SingleOrDefaultAsync(x =>
            x.WorkspaceId == workspaceId &&
            x.Id == storeId &&
            x.IsActive &&
            x.Workspace.IsActive, cancellationToken);

        if (store is null)
            throw new KeyNotFoundException("Active store not found.");

        if (store.Status != StoreStatus.Connected)
        {
            throw new BusinessRuleException(
                "Store must be connected before scheduling publication.");
        }

        if (!providers.IsSupported(store.Provider) ||
            !providers.GetProvider(store.Provider).Capabilities.SupportsProductCreate)
        {
            throw new BusinessRuleException(
                "Product creation is not supported by this marketplace.");
        }

        // Stable request IDs make HTTP client retries idempotent.
        var existingRequest = await db.Set<PublishJob>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.StoreId == storeId &&
                x.ClientRequestId == request.ClientRequestId,
                cancellationToken);

        if (existingRequest is not null)
        {
            if (existingRequest.ProductId != request.ProductId)
                throw new BusinessRuleException(
                    "Client request ID is already used for another product.");

            return Map(existingRequest);
        }

        var product = await db.Products
            .Include(x => x.Images)
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.Id == request.ProductId,
                cancellationToken)
            ?? throw new KeyNotFoundException("Product not found.");

        var listing = await db.ProductListings
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.StoreId == storeId &&
                x.ProductId == request.ProductId,
                cancellationToken);

        var priorJobs = listing is null
            ? Array.Empty<PublishJob>()
            : await db.Set<PublishJob>()
                .AsNoTracking()
                .Where(x => x.WorkspaceId == workspaceId &&
                    x.ProductListingId == listing.Id)
                .ToArrayAsync(cancellationToken);

        PublishJobPolicy.EnsureCanQueue(product, listing, priorJobs);

        if (listing is null)
        {
            listing = new ProductListing
            {
                WorkspaceId = workspaceId,
                StoreId = storeId,
                ProductId = product.Id,
                Store = store,
                Product = product,
                Status = ProductListingStatus.Pending
            };
        }

        var snapshot = PublishJobSnapshotFactory.Capture(product, listing);

        if (db.Entry(listing).State == EntityState.Detached)
        {
            db.ProductListings.Add(listing);
        }
        else
        {
            listing.Status = ProductListingStatus.Pending;
            listing.LastPublishError = null;
            listing.UpdatedAt = DateTime.UtcNow;
        }

        var job = new PublishJob
        {
            WorkspaceId = workspaceId,
            StoreId = storeId,
            ProductId = product.Id,
            ProductListingId = listing.Id,
            Listing = listing,
            ClientRequestId = request.ClientRequestId,
            RequestedByUserId = userId,
            RequestSnapshotJson = snapshot.Json,
            RequestSnapshotHash = snapshot.Sha256,
            Status = PublishJobStatus.Queued,
            AttemptCount = 0
        };

        db.Set<PublishJob>().Add(job);

        // The listing and job are committed atomically. Unique SQL indexes
        // prevent duplicate concurrent requests, including across processes.
        await db.SaveChangesAsync(cancellationToken);

        return Map(job);
    }

    public async Task<PublishJobDto?> GetAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadPermissionAsync(workspaceId, userId, cancellationToken);
        await EnsureStoreAsync(workspaceId, storeId, cancellationToken);

        var job = await db.Set<PublishJob>().AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.StoreId == storeId &&
                x.Id == jobId,
                cancellationToken);

        return job is null ? null : Map(job);
    }

    public async Task<IReadOnlyList<PublishJobDto>> GetRecentAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        await EnsureReadPermissionAsync(workspaceId, userId, cancellationToken);
        await EnsureStoreAsync(workspaceId, storeId, cancellationToken);

        var jobs = await db.Set<PublishJob>()
            .AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId && x.StoreId == storeId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(100)
            .ToListAsync(cancellationToken);

        return jobs.Select(Map).ToArray();
    }

    public async Task<PublishJobDto?> CancelQueuedAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.PublishProducts, cancellationToken);
        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewStores, cancellationToken);

        await EnsureStoreAsync(workspaceId, storeId, cancellationToken);

        var job = await db.Set<PublishJob>()
            .Include(x => x.Listing)
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.StoreId == storeId &&
                x.Id == jobId,
                cancellationToken);

        if (job is null) return null;

        if (job.Status != PublishJobStatus.Queued ||
            job.Listing.Status != ProductListingStatus.Pending)
        {
            throw new BusinessRuleException(
                "Only queued, not-yet-started jobs can be cancelled.");
        }

        var now = DateTimeOffset.UtcNow;
        job.Status = PublishJobStatus.Cancelled;
        job.FinishedAt = now;
        job.UpdatedAt = now.UtcDateTime;
        job.Listing.Status = ProductListingStatus.Draft;
        job.Listing.UpdatedAt = now.UtcDateTime;

        await db.SaveChangesAsync(cancellationToken);
        return Map(job);
    }

    private async Task EnsureReadPermissionAsync(
        Guid workspaceId, Guid userId, CancellationToken ct)
    {
        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewProducts, ct);
        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewStores, ct);
    }

    private async Task EnsureStoreAsync(
        Guid workspaceId, Guid storeId, CancellationToken ct)
    {
        var exists = await db.Stores.AnyAsync(x =>
            x.WorkspaceId == workspaceId &&
            x.Id == storeId &&
            x.Workspace.IsActive, ct);

        if (!exists) throw new KeyNotFoundException("Store not found.");
    }

    private static PublishJobDto Map(PublishJob job) => new(
        job.Id,
        job.WorkspaceId,
        job.StoreId,
        job.ProductId,
        job.ProductListingId,
        job.ClientRequestId,
        job.Status,
        job.AttemptCount,
        job.StartedAt,
        job.FinishedAt,
        job.RemoteOperationId,
        job.RemoteProductId,
        job.LastErrorCode,
        job.LastErrorMessage);
}
