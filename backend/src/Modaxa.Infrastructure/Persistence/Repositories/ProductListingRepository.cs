using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Repositories
{
    public class ProductListingRepository
     : IProductListingRepository
    {
        private readonly AppDbContext _context;

        public ProductListingRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ProductListing?> GetByIdAsync(
            Guid workspaceId,
            Guid listingId,
            CancellationToken cancellationToken = default)
        {
            return await _context.ProductListings
                .FirstOrDefaultAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.Id == listingId,
                    cancellationToken);
        }

        public async Task<IReadOnlyList<ProductListing>>
            GetByProductIdAsync(
                Guid workspaceId,
                Guid productId,
                CancellationToken cancellationToken = default)
        {
            return await _context.ProductListings
                .AsNoTracking()
                .Where(x => x.WorkspaceId == workspaceId
                    && x.ProductId == productId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<ProductListing>>
            GetByStoreIdAsync(
                Guid workspaceId,
                Guid storeId,
                CancellationToken cancellationToken = default)
        {
            return await _context.ProductListings
                .AsNoTracking()
                .Where(x => x.WorkspaceId == workspaceId
                    && x.StoreId == storeId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<ProductListing?>
            GetByProductAndStoreAsync(
                Guid workspaceId,
                Guid productId,
                Guid storeId,
                CancellationToken cancellationToken = default)
        {
            return await _context.ProductListings
                .FirstOrDefaultAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.ProductId == productId
                        && x.StoreId == storeId,
                    cancellationToken);
        }

        public async Task<ProductListing?> GetByExternalIdAsync(
            Guid workspaceId,
            Guid storeId,
            string externalProductId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(
                externalProductId);

            return await _context.ProductListings
                .FirstOrDefaultAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.StoreId == storeId
                        && x.ExternalProductId == externalProductId,
                    cancellationToken);
        }

        public async Task AddAsync(
            Guid workspaceId,
            ProductListing listing,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(listing);

            if (workspaceId == Guid.Empty ||
                listing.ProductId == Guid.Empty ||
                listing.StoreId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Workspace, product and store IDs are required.");
            }

            if (listing.WorkspaceId != Guid.Empty &&
                listing.WorkspaceId != workspaceId)
            {
                throw new InvalidOperationException(
                    "Listing belongs to another workspace.");
            }

            var productExists = await _context.Products
                .AnyAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.Id == listing.ProductId
                        && x.Workspace.IsActive,
                    cancellationToken);

            if (!productExists)
            {
                throw new KeyNotFoundException(
                    "Product was not found.");
            }

            var storeExists = await _context.Stores
                .AnyAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.Id == listing.StoreId
                        && x.IsActive
                        && x.Workspace.IsActive,
                    cancellationToken);

            if (!storeExists)
            {
                throw new KeyNotFoundException(
                    "Active store was not found.");
            }

            listing.WorkspaceId = workspaceId;

            await _context.ProductListings.AddAsync(
                listing,
                cancellationToken);
        }

        public async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(
                cancellationToken);
        }
    }
}
