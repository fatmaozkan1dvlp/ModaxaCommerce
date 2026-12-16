using Modaxa.Application.DTOs.Products;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Repositories
{
    public interface IProductRepository
    {
        Task<IReadOnlyList<Product>> GetAllAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);

        Task<Product?> GetByIdAsync(
            Guid workspaceId,
            Guid productId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Product>> GetShopierProductsAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Guid workspaceId,
            Product product,
            CancellationToken cancellationToken = default);

        Task AddImageAsync(
            Guid workspaceId,
            ProductImage image,
            CancellationToken cancellationToken = default);

        void Delete(Product product);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
