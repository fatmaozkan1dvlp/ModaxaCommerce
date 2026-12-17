using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Infrastructure.Persistence;

namespace Modaxa.Infrastructure.Services;

/// <summary>
/// Locally disconnects one store, atomically deleting its credential and
/// cancelling jobs that have never been dispatched. Does not claim to revoke
/// remote Shopier OAuth tokens (requires verified provider API support).
/// </summary>
public sealed class StoreDisconnectService(
    AppDbContext db,
    IWorkspaceAuthorizationService authorization)
    : IStoreDisconnectService
{
    public async Task<bool> DisconnectAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        await authorization.EnsurePermissionAsync(
            workspaceId, userId,
            WorkspacePermission.ManageStores, cancellationToken);

        var store = await db.Stores
            .SingleOrDefaultAsync(x =>
                x.WorkspaceId == workspaceId &&
                x.Id == storeId &&
                x.Workspace.IsActive,
                cancellationToken);

        if (store is null)
            return false;

        var jobs = await db.PublishJobs
            .Include(x => x.Listing)
            .Where(x => x.WorkspaceId == workspaceId &&
                        x.StoreId == storeId &&
                        (x.Status == PublishJobStatus.Queued ||
                         x.Status == PublishJobStatus.Processing ||
                         x.Status == PublishJobStatus.RequiresReview))
            .ToListAsync(cancellationToken);

        StoreDisconnectPolicy.EnsureSafe(jobs);

        var now = DateTimeOffset.UtcNow;
        foreach (var job in jobs.Where(x => x.Status == PublishJobStatus.Queued))
        {
            job.Status = PublishJobStatus.Cancelled;
            job.FinishedAt = now;
            job.UpdatedAt = now.UtcDateTime;
            if (job.Listing.Status == ProductListingStatus.Pending)
            {
                job.Listing.Status = ProductListingStatus.Draft;
                job.Listing.UpdatedAt = now.UtcDateTime;
            }
        }

        var credential = await db.StoreCredentials
            .SingleOrDefaultAsync(x => x.WorkspaceId == workspaceId &&
                                       x.StoreId == storeId,
                cancellationToken);
        if (credential is not null)
            db.StoreCredentials.Remove(credential);

        store.Status = StoreStatus.Disconnected;
        store.UpdatedAt = now.UtcDateTime;

        // Single database commit; the remote provider is NOT contacted.
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
