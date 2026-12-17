using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Integrations.Marketplace
{
    public interface IMarketplaceProvider
    {
        MarketplaceProvider Provider { get; }

        MarketplaceCapabilities Capabilities { get; }

        Task<MarketplaceStoreInfoDto> GetStoreInfoAsync(
            MarketplaceStoreContext context,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MarketplaceCategoryDto>>
            GetCategoriesAsync(
                MarketplaceStoreContext context,
                CancellationToken cancellationToken = default);

        Task<IReadOnlyList<MarketplaceProductDto>>
            GetProductsAsync(
                MarketplaceStoreContext context,
                CancellationToken cancellationToken = default);

        Task<MarketplacePublishResultDto> CreateProductAsync(
            MarketplaceStoreContext context,
            MarketplaceCreateProductDto product,
            CancellationToken cancellationToken = default);
    }
}
