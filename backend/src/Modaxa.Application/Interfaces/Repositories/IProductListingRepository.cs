using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Repositories
{
    public interface IProductListingRepository
    {
        Task<ProductListing?> GetByIdAsync(
            Guid workspaceId,
            Guid listingId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ProductListing>> GetByProductIdAsync(
            Guid workspaceId,
            Guid productId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ProductListing>> GetByStoreIdAsync(
            Guid workspaceId,
            Guid storeId,
            CancellationToken cancellationToken = default);

        Task<ProductListing?> GetByProductAndStoreAsync(
            Guid workspaceId,
            Guid productId,
            Guid storeId,
            CancellationToken cancellationToken = default);

        Task<ProductListing?> GetByExternalIdAsync(
            Guid workspaceId,
            Guid storeId,
            string externalProductId,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Guid workspaceId,
            ProductListing listing,
            CancellationToken cancellationToken = default);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
