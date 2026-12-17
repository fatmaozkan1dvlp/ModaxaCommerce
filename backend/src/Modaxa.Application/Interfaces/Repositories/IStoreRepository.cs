using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Repositories
{
    public interface IStoreRepository
    {
        Task<IReadOnlyList<Store>> GetAllAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);

        Task<Store?> GetByIdAsync(
            Guid workspaceId,
            Guid storeId,
            CancellationToken cancellationToken = default);

        Task<Store?> GetByExternalIdAsync(
            Guid workspaceId,
            MarketplaceProvider provider,
            string externalStoreId,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Guid workspaceId,
            Store store,
            CancellationToken cancellationToken = default);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
