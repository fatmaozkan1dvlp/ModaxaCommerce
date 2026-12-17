using Modaxa.Application.DTOs.Stores;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IStoreService
    {
        Task<IReadOnlyList<StoreDto>> GetAllAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<StoreDto?> GetByIdAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            CancellationToken cancellationToken = default);

        Task<StoreDto> CreateAsync(
            Guid workspaceId,
            Guid userId,
            CreateStoreDto request,
            CancellationToken cancellationToken = default);

        Task<bool> UpdateAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            UpdateStoreDto request,
            CancellationToken cancellationToken = default);

        Task<bool> DeactivateAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            CancellationToken cancellationToken = default);

        Task<bool> ActivateAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            CancellationToken cancellationToken = default);
    }
}
