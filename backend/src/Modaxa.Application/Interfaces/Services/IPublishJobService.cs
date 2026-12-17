using Modaxa.Application.DTOs.Marketplace;

namespace Modaxa.Application.Interfaces.Services;

public interface IPublishJobService
{
    Task<PublishJobDto> EnqueueAsync(
        Guid workspaceId, Guid userId, Guid storeId,
        EnqueuePublishJobRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PublishJobDto?> GetAsync(
        Guid workspaceId, Guid userId, Guid storeId, Guid jobId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PublishJobDto>> GetRecentAsync(
        Guid workspaceId, Guid userId, Guid storeId,
        CancellationToken cancellationToken = default);

    Task<PublishJobDto?> CancelQueuedAsync(
        Guid workspaceId, Guid userId, Guid storeId, Guid jobId,
        CancellationToken cancellationToken = default);
}
