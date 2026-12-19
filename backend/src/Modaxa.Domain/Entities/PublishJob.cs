using Modaxa.Domain.Common;
using Modaxa.Domain.Enums;

namespace Modaxa.Domain.Entities;

/// <summary>
/// One durable client-requested create operation for a store listing.
/// A separate record exists for each attempt; ClientRequestId supports
/// idempotent API submission independently from the marketplace.
/// </summary>
public sealed class PublishJob : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid StoreId { get; set; }
    public Guid ProductId { get; set; }
    public Guid ProductListingId { get; set; }

    public ProductListing Listing { get; set; } = null!;

    public Guid ClientRequestId { get; set; }
    public Guid RequestedByUserId { get; set; }

    public PublishJobStatus Status { get; set; } = PublishJobStatus.Queued;

    public Guid? LeaseId { get; set; }
    public DateTimeOffset? LeaseExpiresAt { get; set; }

    public int AttemptCount { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    // Fixed at enqueue time. Consumers must not re-read mutable product data.
    public string? RequestSnapshotJson { get; set; }
    public string? RequestSnapshotHash { get; set; }

    public string? RemoteOperationId { get; set; }
    public string? RemoteProductId { get; set; }
    public string? LastErrorCode { get; set; }
    public string? LastErrorMessage { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
