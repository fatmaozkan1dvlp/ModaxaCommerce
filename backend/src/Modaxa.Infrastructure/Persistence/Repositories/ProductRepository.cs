using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly AppDbContext _context;

        public ProductRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<Product>> GetAllAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .AsNoTracking()
                .Where(x => x.WorkspaceId == workspaceId)
                .Include(x => x.Category)
                .Include(x => x.Images)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<Product?> GetByIdAsync(
            Guid workspaceId,
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .Include(x => x.Category)
                .Include(x => x.Images)
                .SingleOrDefaultAsync(x =>
                    x.Id == productId &&
                    x.WorkspaceId == workspaceId,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<Product>>
            GetShopierProductsAsync(
                Guid workspaceId,
                CancellationToken cancellationToken = default)
        {
            return await _context.Products
                .Where(x =>
                    x.WorkspaceId == workspaceId &&
                    x.ShopierProductId != null)
                .Include(x => x.Images)
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(
            Guid workspaceId,
            Product product,
            CancellationToken cancellationToken = default)
        {
            if (workspaceId == Guid.Empty)
            {
                throw new BusinessRuleException(
                    "Workspace ID is required.");
            }

            if (product.WorkspaceId != Guid.Empty &&
                product.WorkspaceId != workspaceId)
            {
                throw new BusinessRuleException(
                    "Invalid product workspace.");
            }

            product.WorkspaceId = workspaceId;

            await _context.Products.AddAsync(
                product,
                cancellationToken);
        }

        public async Task AddImageAsync(
            Guid workspaceId,
            ProductImage image,
            CancellationToken cancellationToken = default)
        {
            var productExists = await _context.Products
                .AnyAsync(x =>
                    x.Id == image.ProductId &&
                    x.WorkspaceId == workspaceId,
                    cancellationToken);

            if (!productExists)
            {
                throw new KeyNotFoundException(
                    "Product not found.");
            }

            await _context.ProductImages.AddAsync(
                image,
                cancellationToken);
        }

        public void Delete(Product product)
        {
            _context.Products.Remove(product);
        }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return _context.SaveChangesAsync(
                cancellationToken);
        }

    }
}
