using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Repositories
{
    public interface IStoreCredentialRepository
    {
        Task<StoreCredential?> GetByStoreIdAsync(
            Guid workspaceId,
            Guid storeId,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Guid workspaceId,
            Guid storeId,
            StoreCredential credential,
            CancellationToken cancellationToken = default);

        void Delete(StoreCredential credential);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
