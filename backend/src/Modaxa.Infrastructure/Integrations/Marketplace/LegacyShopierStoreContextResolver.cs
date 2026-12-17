using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Domain.Enums;

namespace Modaxa.Infrastructure.Integrations.Marketplace;

public sealed class LegacyShopierStoreContextResolver(
    IConfiguration configuration,
    IHostEnvironment environment) : ILegacyShopierStoreContextResolver
{
    public MarketplaceStoreContext Resolve(Guid workspaceId, Guid? storeId = null)
    {
        if (!environment.IsDevelopment() ||
            !Guid.TryParse(configuration["Shopier:LegacyWorkspaceId"], out var allowedWorkspace) ||
            allowedWorkspace == Guid.Empty || allowedWorkspace != workspaceId ||
            !Guid.TryParse(configuration["Shopier:LegacyStoreId"], out var allowedStore) ||
            allowedStore == Guid.Empty ||
            (storeId.HasValue && storeId.Value != allowedStore))
        {
            throw new UnauthorizedAccessException("Legacy Shopier store access denied.");
        }

        return new MarketplaceStoreContext(workspaceId, allowedStore, MarketplaceProvider.Shopier);
    }
}
