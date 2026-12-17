using Modaxa.Domain.Enums;

namespace Modaxa.Application.DTOs.Marketplace;

public sealed record PublishJobDto(
    Guid Id,
    Guid WorkspaceId,
    Guid StoreId,
    Guid ProductId,
    Guid ListingId,
    Guid ClientRequestId,
    PublishJobStatus Status,
    int AttemptCount,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    string? RemoteOperationId,
    string? RemoteProductId,
    string? LastErrorCode,
    string? LastErrorMessage);
