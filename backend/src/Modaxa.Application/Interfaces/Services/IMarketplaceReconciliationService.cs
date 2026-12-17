using Modaxa.Application.DTOs.Products;

namespace Modaxa.Application.Interfaces.Services;

public interface IMarketplaceReconciliationService
{
    Task<ProductPublishResultDto?> ReconcileAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        Guid listingId,
        string remoteProductId,
        CancellationToken cancellationToken = default);
}
