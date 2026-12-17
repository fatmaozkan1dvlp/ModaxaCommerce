using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Repositories
{
    public class StoreRepository : IStoreRepository
    {
        private readonly AppDbContext _context;

        public StoreRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<Store>> GetAllAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Stores
                .AsNoTracking()
                .Where(x => x.WorkspaceId == workspaceId)
                .OrderByDescending(x => x.IsActive)
                .ThenByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        public async Task<Store?> GetByIdAsync(
            Guid workspaceId,
            Guid storeId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Stores
                .FirstOrDefaultAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.Id == storeId,
                    cancellationToken);
        }

        public async Task<Store?> GetByExternalIdAsync(
            Guid workspaceId,
            MarketplaceProvider provider,
            string externalStoreId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(externalStoreId))
            {
                throw new ArgumentException(
                    "External store ID cannot be empty.",
                    nameof(externalStoreId));
            }

            return await _context.Stores
                .FirstOrDefaultAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.Provider == provider
                        && x.ExternalStoreId == externalStoreId,
                    cancellationToken);
        }

        public async Task AddAsync(
            Guid workspaceId,
            Store store,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(store);

            if (workspaceId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Workspace ID cannot be empty.",
                    nameof(workspaceId));
            }

            if (store.WorkspaceId != Guid.Empty
                && store.WorkspaceId != workspaceId)
            {
                throw new InvalidOperationException(
                    "Store belongs to a different workspace.");
            }

            store.WorkspaceId = workspaceId;

            await _context.Stores.AddAsync(
                store,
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
