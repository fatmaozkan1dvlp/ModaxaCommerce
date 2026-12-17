using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Integrations.Marketplace
{
    public sealed class LegacyShopierStoreGuard
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly IStoreRepository _storeRepository;

        public LegacyShopierStoreGuard(
            IConfiguration configuration,
            IHostEnvironment environment,
            IStoreRepository storeRepository)
        {
            _configuration = configuration;
            _environment = environment;
            _storeRepository = storeRepository;
        }

        public async Task EnsureAccessAsync(
            MarketplaceStoreContext context,
            CancellationToken cancellationToken = default)
        {
            if (!_environment.IsDevelopment())
            {
                throw new UnauthorizedAccessException(
                    "Legacy Shopier access is development-only.");
            }

            if (context.Provider != MarketplaceProvider.Shopier)
            {
                throw new UnauthorizedAccessException(
                    "Invalid marketplace provider.");
            }

            if (!Guid.TryParse(
                    _configuration["Shopier:LegacyWorkspaceId"],
                    out var workspaceId)
                || workspaceId == Guid.Empty
                || workspaceId != context.WorkspaceId)
            {
                throw new UnauthorizedAccessException(
                    "Legacy workspace access denied.");
            }

            if (!Guid.TryParse(
                    _configuration["Shopier:LegacyStoreId"],
                    out var storeId)
                || storeId == Guid.Empty
                || storeId != context.StoreId)
            {
                throw new UnauthorizedAccessException(
                    "Legacy store access denied.");
            }

            var store = await _storeRepository.GetByIdAsync(
                context.WorkspaceId,
                context.StoreId,
                cancellationToken);

            if (store is null ||
                !store.IsActive ||
                store.Provider != MarketplaceProvider.Shopier ||
                store.Status != StoreStatus.Connected)
            {
                throw new UnauthorizedAccessException(
                    "Invalid or inactive Shopier store.");
            }
        }
    }
}
