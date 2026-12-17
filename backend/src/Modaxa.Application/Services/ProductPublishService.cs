using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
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
    public sealed class ProductPublishService : IProductPublishService
    {
        private readonly IProductRepository _products;
        private readonly IProductListingRepository _listings;
        private readonly IStoreRepository _stores;
        private readonly IMarketplaceProviderFactory _factory;
        private readonly ILegacyShopierStoreContextResolver _resolver;
        private readonly ILegacyShopierAccessService _access;

        private static readonly SemaphoreSlim PublishLock = new(1, 1);

        public ProductPublishService(
            IProductRepository products,
            IProductListingRepository listings,
            IStoreRepository stores,
            IMarketplaceProviderFactory factory,
            ILegacyShopierStoreContextResolver resolver,
            ILegacyShopierAccessService access)
        {
            _products = products;
            _listings = listings;
            _stores = stores;
            _factory = factory;
            _resolver = resolver;
            _access = access;
        }

        // Eski endpoint: StoreId yapılandırmadan alınır.
        public async Task<ProductPublishResultDto?> PublishAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            var context = _resolver.Resolve(workspaceId);

            return await PublishAsync(
                workspaceId,
                userId,
                context.StoreId,
                productId,
                cancellationToken);
        }

        // Yeni endpoint: StoreId açıkça belirtilir.
        public async Task<ProductPublishResultDto?> PublishAsync(
            Guid workspaceId,
            Guid userId,
            Guid storeId,
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            await PublishLock.WaitAsync(cancellationToken);

            try
            {
                await _access.EnsureAccessAsync(
                    workspaceId,
                    userId,
                    cancellationToken);

                var context = _resolver.Resolve(
                    workspaceId,
                    storeId);

                return await PublishCoreAsync(
                    context,
                    productId,
                    cancellationToken);
            }
            finally
            {
                PublishLock.Release();
            }
        }

        private async Task<ProductPublishResultDto?> PublishCoreAsync(
            MarketplaceStoreContext context,
            Guid productId,
            CancellationToken cancellationToken)
        {
            var store = await _stores.GetByIdAsync(
                context.WorkspaceId,
                context.StoreId,
                cancellationToken);

            if (store is null || !store.IsActive)
            {
                throw new KeyNotFoundException(
                    "Active store was not found.");
            }

            if (store.Provider != context.Provider)
            {
                throw new BusinessRuleException(
                    "Store provider does not match.");
            }

            var provider = _factory.GetProvider(store.Provider);

            if (!provider.Capabilities.SupportsProductCreate)
            {
                throw new BusinessRuleException(
                    "Provider does not support product creation.");
            }

            var product = await _products.GetByIdAsync(
                context.WorkspaceId,
                productId,
                cancellationToken);

            if (product is null)
                return null;

            var existingListing =
                await _listings.GetByProductAndStoreAsync(
                    context.WorkspaceId,
                    productId,
                    context.StoreId,
                    cancellationToken);

            if (existingListing is not null)
            {
                throw new BusinessRuleException(
                    "Product already has a listing for this store. " +
                    "Existing listings cannot be published again.");
            }

            ValidateProduct(product);

            var listing = new ProductListing
            {
                WorkspaceId = context.WorkspaceId,
                StoreId = context.StoreId,
                ProductId = product.Id,
                Status = ProductListingStatus.Publishing
            };

            var request = CreateRequest(
                product,
                listing.Id);

            // Önce yerel durumu kaydet.
            // Product ve ProductListing aynı DbContext
            // üzerinden tek SaveChanges ile yazılır.
            await _listings.AddAsync(
                context.WorkspaceId,
                listing,
                cancellationToken);

            product.Status = ProductStatus.Publishing;
            product.LastPublishError = null;
            product.UpdatedAt = DateTime.UtcNow;

            await _products.SaveChangesAsync(cancellationToken);

            MarketplacePublishResultDto remoteResult;

            try
            {
                remoteResult = await provider.CreateProductAsync(
                    context,
                    request,
                    cancellationToken);
            }
            catch (Exception)
            {
                // Uzak tarafta işlem başarılı olmuş olabilir.
                // Otomatik tekrar gönderim yasak.
                remoteResult = new MarketplacePublishResultDto
                {
                    Outcome = MarketplacePublishOutcome.RequiresReview,
                    ErrorCode = "PUBLISH_OUTCOME_UNKNOWN",
                    Message =
                        "Remote publishing result requires verification."
                };
            }

            ApplyPublishResult(
                product,
                listing,
                remoteResult);

            // İstek iptal edilmiş olsa bile uzak işlem
            // sonucunu kaydetmeyi dene.
            await _products.SaveChangesAsync(CancellationToken.None);

            return CreateResult(product, listing);
        }

        private static MarketplaceCreateProductDto CreateRequest(
            Product product,
            Guid listingId)
        {
            return new MarketplaceCreateProductDto
            {
                ProductId = product.Id,
                ListingId = listingId,
                Title = product.Name,
                Description = product.Description,
                SKU = product.SKU,
                Price = product.Price,
                Stock = product.Stock,
                Currency = product.Currency,
                ProductType = product.ProductType,

                Images = product.Images
                    .OrderByDescending(x => x.IsMainImage)
                    .ThenBy(x => x.DisplayOrder)
                    .Select((image, index) =>
                        new MarketplaceImageDto
                        {
                            Url = image.RemoteUrl!,
                            Placement = index + 1,
                            IsMainImage = index == 0
                        })
                    .ToList()
            };
        }

        private static void ValidateProduct(Product product)
        {
            if (product.Status != ProductStatus.Draft)
            {
                throw new BusinessRuleException(
                    "Only draft products can be published.");
            }

            if (!string.IsNullOrWhiteSpace(
                product.ShopierProductId))
            {
                throw new BusinessRuleException(
                    "Product is already linked to Shopier.");
            }

            if (string.IsNullOrWhiteSpace(product.Name) ||
                product.Name.Trim().Length > 250)
            {
                throw new BusinessRuleException(
                    "Invalid product name.");
            }

            if (product.Price <= 0 ||
                product.Price > 9999999999999999.99m ||
                decimal.Round(product.Price, 2) != product.Price)
            {
                throw new BusinessRuleException(
                    "Invalid product price.");
            }

            if (product.Stock < 0)
            {
                throw new BusinessRuleException(
                    "Invalid product stock.");
            }

            if (product.Currency != "TRY")
            {
                throw new BusinessRuleException(
                    "Only TRY is currently supported.");
            }

            if (product.ProductType != "physical")
            {
                throw new BusinessRuleException(
                    "Only physical products are supported.");
            }

            if (product.Images.Count is < 1 or > 5)
            {
                throw new BusinessRuleException(
                    "Product requires between 1 and 5 images.");
            }

            foreach (var image in product.Images)
            {
                if (string.IsNullOrWhiteSpace(image.RemoteUrl) ||
                    image.RemoteUrl.Length > 2048 ||
                    !Uri.TryCreate(
                        image.RemoteUrl,
                        UriKind.Absolute,
                        out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps ||
                    string.IsNullOrWhiteSpace(uri.Host) ||
                    !string.IsNullOrEmpty(uri.UserInfo))
                {
                    throw new BusinessRuleException(
                        "All images must have valid HTTPS URLs.");
                }
            }
        }

        private static void ApplyPublishResult(
            Product product,
            ProductListing listing,
            MarketplacePublishResultDto result)
        {
            var now = DateTimeOffset.UtcNow;

            if (result.Outcome == MarketplacePublishOutcome.Published &&
                !string.IsNullOrWhiteSpace(result.ExternalProductId) &&
                result.ExternalProductId.Length <= 100)
            {
                listing.Status = ProductListingStatus.Published;
                listing.ExternalProductId = result.ExternalProductId;
                listing.ExternalProductUrl = result.ExternalProductUrl;
                listing.PublishedAt = now;
                listing.LastSyncedAt = now;
                listing.ExternalCreatedAt =
                    result.Product?.ExternalCreatedAt;
                listing.ExternalUpdatedAt =
                    result.Product?.ExternalUpdatedAt;
                listing.LastPublishError = null;

                product.Status = ProductStatus.Published;
                product.ShopierProductId = result.ExternalProductId;
                product.ShopierUrl = result.ExternalProductUrl;
                product.PublishedAt = now.UtcDateTime;
                product.LastSyncedAt = now;
                product.LastPublishError = null;

                if (result.Product is not null)
                {
                    ApplyRemoteProductData(
                        product,
                        result.Product);

                    SyncPublishedImages(
                        product,
                        result.Product.Images);
                }
            }
            else if (result.Outcome == MarketplacePublishOutcome.Rejected)
            {
                listing.Status = ProductListingStatus.Failed;
                product.Status = ProductStatus.Failed;

                listing.LastPublishError =
                    Shorten(result.Message ?? "Publishing rejected.");

                product.LastPublishError =
                    listing.LastPublishError;
            }
            else if (result.Outcome == MarketplacePublishOutcome.Accepted)
            {
                listing.Status = ProductListingStatus.Pending;
                product.Status = ProductStatus.Pending;

                listing.LastPublishError =
                    "Remote publishing is pending verification.";

                product.LastPublishError =
                    listing.LastPublishError;
            }
            else
            {
                listing.Status = ProductListingStatus.RequiresReview;

                // Eski senkronizasyonun bu ürünü
                // yanlışlıkla değiştirmesini engelle.
                product.Status = ProductStatus.Publishing;

                listing.LastPublishError =
                    "Remote publishing outcome is unknown. " +
                    "Manual verification is required.";

                product.LastPublishError =
                    listing.LastPublishError;
            }

            product.UpdatedAt = DateTime.UtcNow;
            listing.UpdatedAt = DateTime.UtcNow;
        }

        private static void ApplyRemoteProductData(
            Product product,
            MarketplaceProductDto remote)
        {
            product.ShopierStockStatus = remote.ExternalStatus;
            product.ProductType = remote.ProductType;
            product.Stock = remote.Stock;
            product.Currency = remote.Currency;
            product.Price = remote.Price;

            product.HasDiscount = remote.HasDiscount;
            product.DiscountedPrice = remote.HasDiscount
                ? remote.DiscountedPrice
                : null;

            product.ShippingPrice = remote.ShippingPrice;
            product.VatPercent = remote.VatPercent;
            product.ShippingPayer = remote.ShippingPayer;
            product.DispatchDuration = remote.DispatchDuration;
            product.CustomListing = remote.CustomListing;
            product.CustomNote = remote.CustomNote;
            product.ShopierCreatedAt = remote.ExternalCreatedAt;
            product.ShopierUpdatedAt = remote.ExternalUpdatedAt;
        }

        private static void SyncPublishedImages(
            Product product,
            IReadOnlyList<MarketplaceImageDto> remoteImages)
        {
            var localImages = product.Images
                .OrderByDescending(x => x.IsMainImage)
                .ThenBy(x => x.DisplayOrder)
                .ToList();

            var images = remoteImages
                .OrderBy(x => x.Placement)
                .ToList();

            if (localImages.Count != images.Count)
                return;

            if (!images.Select(x => x.Placement)
                .SequenceEqual(
                    Enumerable.Range(1, images.Count)))
            {
                return;
            }

            if (images.Any(x =>
                string.IsNullOrWhiteSpace(x.ExternalMediaId) ||
                x.ExternalMediaId.Length > 100 ||
                string.IsNullOrWhiteSpace(x.Url) ||
                x.Url.Length > 2048 ||
                !Uri.TryCreate(
                    x.Url,
                    UriKind.Absolute,
                    out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps))
            {
                return;
            }

            if (images.Select(x => x.ExternalMediaId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != images.Count)
            {
                return;
            }

            for (var index = 0; index < images.Count; index++)
            {
                var local = localImages[index];
                var remote = images[index];

                local.ShopierMediaId = remote.ExternalMediaId;
                local.RemoteUrl = remote.Url;
                local.DisplayOrder = index + 1;
                local.UpdatedAt = DateTime.UtcNow;
            }
        }

        private static ProductPublishResultDto CreateResult(
            Product product,
            ProductListing listing)
        {
            var success =
                listing.Status == ProductListingStatus.Published;

            var requiresReview =
                listing.Status == ProductListingStatus.RequiresReview ||
                listing.Status == ProductListingStatus.Pending;

            return new ProductPublishResultDto
            {
                ProductId = product.Id,
                Success = success,
                RequiresReview = requiresReview,
                ShopierProductId = listing.ExternalProductId,
                ShopierUrl = listing.ExternalProductUrl,
                Status = product.Status,
                PublishedAt = product.PublishedAt,
                Message = success
                    ? "Product published successfully."
                    : listing.LastPublishError
            };
        }

        private static string Shorten(string value)
        {
            return value.Length <= 2000
                ? value
                : value[..2000];
        }
    }
}
