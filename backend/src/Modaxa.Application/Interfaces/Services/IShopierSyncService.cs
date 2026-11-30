using Modaxa.Application.DTOs.Shopier;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IShopierSyncService
    {
        Task<SyncResultDto> SyncCategoriesAsync(
       CancellationToken cancellationToken = default);

        Task<SyncResultDto> SyncProductsAsync(
            CancellationToken cancellationToken = default);
    }
}
