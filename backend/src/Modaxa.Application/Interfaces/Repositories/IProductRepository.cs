using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interface.Repositories
{
    public interface IProductRepository
    {
        Task<IReadOnlyList<Product>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<Product?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Product>> GetShopierProductsAsync(
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Product product,
            CancellationToken cancellationToken = default);

        Task AddImageAsync(
            ProductImage image,
            CancellationToken cancellationToken = default);

        void Update(Product product);

        void Delete(Product product);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
