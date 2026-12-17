using Modaxa.Application.DTOs.Stores;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Services
{
    public class StoreService : IStoreService
    {
        private readonly IStoreRepository _storeRepository;
        private readonly IWorkspaceAuthorizationService _authorization;

        public StoreService(
            IStoreRepository storeRepository,
            IWorkspaceAuthorizationService authorization)
        {
            _storeRepository = storeRepository;
            _authorization = authorization;
        }

        public async Task<IReadOnlyList<StoreDto>> GetAllAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ViewStores,
                cancellationToken);

            var stores = await _storeRepository.GetAllAsync(
                workspaceId,
                cancellationToken);

            return stores.Select(MapToDto).ToList();
        }

        public async Task<StoreDto?> GetByIdAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ViewStores,
                cancellationToken);

            var store = await _storeRepository.GetByIdAsync(
                workspaceId,
                storeId,
                cancellationToken);

            return store is null ? null : MapToDto(store);
        }

        public async Task<StoreDto> CreateAsync(
            Guid workspaceId,
            Guid userId,
            CreateStoreDto request,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageStores,
                cancellationToken);

            var name = ValidateName(request.Name);

            if (request.Provider != MarketplaceProvider.Shopier)
            {
                throw new BusinessRuleException(
                    "This marketplace provider is not supported yet.");
            }

            var store = new Store
            {
                WorkspaceId = workspaceId,
                Name = name,
                Provider = request.Provider,
                Status = StoreStatus.PendingConnection,
                IsActive = true
            };

            await _storeRepository.AddAsync(
                workspaceId,
                store,
                cancellationToken);

            await _storeRepository.SaveChangesAsync(
                cancellationToken);

            return MapToDto(store);
        }

        public async Task<bool> UpdateAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            UpdateStoreDto request,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageStores,
                cancellationToken);

            var store = await _storeRepository.GetByIdAsync(
                workspaceId,
                storeId,
                cancellationToken);

            if (store is null)
                return false;

            if (!store.IsActive)
            {
                throw new BusinessRuleException(
                    "Inactive stores cannot be updated.");
            }

            var name = ValidateName(request.Name);

            if (store.Name == name)
                return true;

            store.Name = name;
            store.UpdatedAt = DateTime.UtcNow;

            await _storeRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> DeactivateAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageStores,
                cancellationToken);

            var store = await _storeRepository.GetByIdAsync(
                workspaceId,
                storeId,
                cancellationToken);

            if (store is null)
                return false;

            if (!store.IsActive)
                return true;

            if (store.Status == StoreStatus.Connected ||
                store.Status == StoreStatus.ConnectionError ||
                store.ExternalStoreId is not null)
            {
                throw new BusinessRuleException(
                    "Connected or previously linked stores must be disconnected first.");
            }

            store.IsActive = false;
            store.Status = StoreStatus.Disconnected;
            store.UpdatedAt = DateTime.UtcNow;

            await _storeRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> ActivateAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageStores,
                cancellationToken);

            var store = await _storeRepository.GetByIdAsync(
                workspaceId,
                storeId,
                cancellationToken);

            if (store is null)
                return false;

            if (store.IsActive)
                return true;

            store.IsActive = true;
            store.Status = StoreStatus.PendingConnection;
            store.UpdatedAt = DateTime.UtcNow;

            await _storeRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        private static string ValidateName(string? name)
        {
            var normalizedName = name?.Trim() ?? string.Empty;

            if (normalizedName.Length < 2 ||
                normalizedName.Length > 150)
            {
                throw new BusinessRuleException(
                    "Store name must be between 2 and 150 characters.");
            }

            return normalizedName;
        }

        private static StoreDto MapToDto(Store store)
        {
            return new StoreDto
            {
                Id = store.Id,
                WorkspaceId = store.WorkspaceId,
                Provider = store.Provider,
                Name = store.Name,
                ExternalStoreId = store.ExternalStoreId,
                StoreUrl = store.StoreUrl,
                Status = store.Status,
                IsActive = store.IsActive,
                ConnectedAt = store.ConnectedAt,
                LastSyncedAt = store.LastSyncedAt,
                CreatedAt = store.CreatedAt,
                UpdatedAt = store.UpdatedAt
            };
        }
    }
}
