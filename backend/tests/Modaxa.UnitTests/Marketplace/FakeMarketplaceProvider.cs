using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.UnitTests.Marketplace
{
    public sealed class FakeMarketplaceProvider : IMarketplaceProvider
    {
        public MarketplaceProvider Provider =>
            MarketplaceProvider.Shopier;

        public MarketplaceCapabilities Capabilities { get; } = new()
        {
            SupportsProductRead = true,
            SupportsProductCreate = true,
            SupportsCategoryRead = true,
            SupportsRemoteImageUrls = true,
            MaxImagesPerProduct = 5
        };

        public Task<MarketplaceStoreInfoDto> GetStoreInfoAsync(
            MarketplaceStoreContext context,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new MarketplaceStoreInfoDto
            {
                ExternalStoreId = "fake-shop",
                Name = "Test Shopier Store"
            });
        }

        public Task<IReadOnlyList<MarketplaceCategoryDto>>
            GetCategoriesAsync(
                MarketplaceStoreContext context,
                CancellationToken cancellationToken = default)
        {
            IReadOnlyList<MarketplaceCategoryDto> result =
                new List<MarketplaceCategoryDto>
                {
                new()
                {
                    ExternalCategoryId = "category-1",
                    Name = "Test Category"
                }
                };

            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<MarketplaceProductDto>>
            GetProductsAsync(
                MarketplaceStoreContext context,
                CancellationToken cancellationToken = default)
        {
            IReadOnlyList<MarketplaceProductDto> result =
                new List<MarketplaceProductDto>();

            return Task.FromResult(result);
        }

        public Task<MarketplacePublishResultDto> CreateProductAsync(
            MarketplaceStoreContext context,
            MarketplaceCreateProductDto product,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Published,
                ExternalProductId = "fake-product-123",
                ExternalProductUrl =
                    "https://example.com/test-product"
            });
        }
    }
}
