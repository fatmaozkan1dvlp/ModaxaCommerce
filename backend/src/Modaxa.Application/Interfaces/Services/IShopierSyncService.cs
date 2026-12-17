using Modaxa.Application.DTOs.Shopier;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IShopierSyncService
    {
        Task<SyncResultDto> SyncCategoriesAsync(Guid workspaceId, Guid userId,
         CancellationToken cancellationToken = default);
        Task<SyncResultDto> SyncProductsAsync(Guid workspaceId, Guid userId,
            CancellationToken cancellationToken = default);
        Task<SyncResultDto> SyncCategoriesAsync(Guid workspaceId, Guid userId, Guid storeId,
            CancellationToken cancellationToken = default);
        Task<SyncResultDto> SyncProductsAsync(Guid workspaceId, Guid userId, Guid storeId,
            CancellationToken cancellationToken = default);

    }
}
