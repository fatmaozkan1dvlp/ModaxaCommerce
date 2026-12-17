using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Repositories
{
    public class StoreCredentialRepository
    : IStoreCredentialRepository
    {
        private readonly AppDbContext _context;

        public StoreCredentialRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<StoreCredential?> GetByStoreIdAsync(
            Guid workspaceId,
            Guid storeId,
            CancellationToken cancellationToken = default)
        {
            return await _context.StoreCredentials
                .FirstOrDefaultAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.StoreId == storeId,
                    cancellationToken);
        }

        public async Task AddAsync(
            Guid workspaceId,
            Guid storeId,
            StoreCredential credential,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(credential);

            if (workspaceId == Guid.Empty ||
                storeId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Workspace ID and Store ID are required.");
            }

            if (credential.WorkspaceId != Guid.Empty &&
                credential.WorkspaceId != workspaceId)
            {
                throw new InvalidOperationException(
                    "Credential belongs to another workspace.");
            }

            if (credential.StoreId != Guid.Empty &&
                credential.StoreId != storeId)
            {
                throw new InvalidOperationException(
                    "Credential belongs to another store.");
            }

            var storeExists = await _context.Stores
                .AnyAsync(
                    x => x.WorkspaceId == workspaceId
                        && x.Id == storeId
                        && x.IsActive
                        && x.Workspace.IsActive,
                    cancellationToken);

            if (!storeExists)
            {
                throw new KeyNotFoundException(
                    "Active store was not found.");
            }

            credential.WorkspaceId = workspaceId;
            credential.StoreId = storeId;

            await _context.StoreCredentials.AddAsync(
                credential,
                cancellationToken);
        }

        public void Delete(StoreCredential credential)
        {
            _context.StoreCredentials.Remove(credential);
        }

        public async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(
                cancellationToken);
        }
    }
}
