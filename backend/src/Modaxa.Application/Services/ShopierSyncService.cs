using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Domain.Exceptions;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;

namespace Modaxa.Application.Services
{
    public class ShopierSyncService : IShopierSyncService
    {

        private readonly IMarketplaceProviderFactory _providerFactory;
        private readonly ILegacyShopierStoreContextResolver _contextResolver;
        private readonly IProductListingRepository _listingRepository;
        private static readonly SemaphoreSlim SyncLock = new(1, 1);
        private readonly ICategoryRepository _categoryRepository;
        private readonly IProductRepository _productRepository;
        private readonly ILegacyShopierAccessService _shopierAccess;

        public ShopierSyncService(
            IMarketplaceProviderFactory providerFactory,
            ILegacyShopierStoreContextResolver contextResolver,
            IProductListingRepository listingRepository,
            ICategoryRepository categoryRepository,
            IProductRepository productRepository,
            ILegacyShopierAccessService shopierAccess)
        {
            _providerFactory = providerFactory;
            _contextResolver = contextResolver;
            _listingRepository = listingRepository;
            _categoryRepository = categoryRepository;
            _productRepository = productRepository;
            _shopierAccess = shopierAccess;
        }


        // KATEGORI SENKRONIZASYONU

        public Task<SyncResultDto> SyncCategoriesAsync(
            Guid workspaceId, Guid userId,
            CancellationToken cancellationToken = default)
            => RunLockedAsync(() => SyncCategoriesCoreAsync(workspaceId, userId, null, cancellationToken), cancellationToken);

        public Task<SyncResultDto> SyncCategoriesAsync(
            Guid workspaceId, Guid userId, Guid storeId,
            CancellationToken cancellationToken = default)
            => RunLockedAsync(() => SyncCategoriesCoreAsync(workspaceId, userId, storeId, cancellationToken), cancellationToken);

        private async Task<SyncResultDto> SyncCategoriesCoreAsync(
            Guid workspaceId, Guid userId, Guid? storeId,
            CancellationToken cancellationToken)
        {
            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var result = new SyncResultDto
            {
                StartedAt = DateTimeOffset.UtcNow
            };

            var context = _contextResolver.Resolve(workspaceId, storeId);
            var provider = _providerFactory.GetProvider(context.Provider);
            var shopierCategories = await provider.GetCategoriesAsync(context, cancellationToken);

            result.TotalReceived = shopierCategories.Count;

            var localCategories = await _categoryRepository
                .GetShopierCategoriesAsync(
                 workspaceId,
                 cancellationToken);

            var categoryMap = localCategories.ToDictionary(
                x => x.ShopierCategoryId!,
                StringComparer.OrdinalIgnoreCase);

            var processedIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var source in shopierCategories)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var shopierId = source.ExternalCategoryId?.Trim();
                var title = source.Name?.Trim();

                if (string.IsNullOrWhiteSpace(shopierId) ||
                    string.IsNullOrWhiteSpace(title) ||
                    shopierId.Length > 100 ||
                    title.Length > 150 ||
                    !processedIds.Add(shopierId))
                {
                    result.Skipped++;
                    continue;
                }

                if (categoryMap.TryGetValue(
                    shopierId, out var category))
                {
                    if (category.Name != title ||
                        category.Placement != source.Placement)
                    {
                        category.Name = title;
                        category.Placement = source.Placement;
                        category.UpdatedAt = DateTime.UtcNow;

                        result.Updated++;
                    }
                    else
                    {
                        result.Unchanged++;
                    }
                }
                else
                {
                    var newCategory = new Category
                    {
                        WorkspaceId = workspaceId,
                        Name = title,
                        ShopierCategoryId = shopierId,
                        Placement = source.Placement
                    };

                    await _categoryRepository.AddAsync(
                        workspaceId,
                        newCategory,
                        cancellationToken);

                    categoryMap.Add(shopierId, newCategory);

                    result.Added++;
                }
            }

            await _categoryRepository.SaveChangesAsync(
                cancellationToken);

            result.CompletedAt = DateTimeOffset.UtcNow;

            return result;
        }

        // URUN SENKRONIZASYONU

        public Task<SyncResultDto> SyncProductsAsync(
            Guid workspaceId, Guid userId,
            CancellationToken cancellationToken = default)
            => RunLockedAsync(() => SyncProductsCoreAsync(workspaceId, userId, null, cancellationToken), cancellationToken);

        public Task<SyncResultDto> SyncProductsAsync(
            Guid workspaceId, Guid userId, Guid storeId,
            CancellationToken cancellationToken = default)
            => RunLockedAsync(() => SyncProductsCoreAsync(workspaceId, userId, storeId, cancellationToken), cancellationToken);

        private async Task<SyncResultDto> SyncProductsCoreAsync(
            Guid workspaceId, Guid userId, Guid? storeId,
            CancellationToken cancellationToken)
        {
            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var result = new SyncResultDto
            {
                StartedAt = DateTimeOffset.UtcNow
            };

            var context = _contextResolver.Resolve(workspaceId, storeId);
            var provider = _providerFactory.GetProvider(context.Provider);
            var shopierProducts = await provider.GetProductsAsync(context, cancellationToken);

            result.TotalReceived = shopierProducts.Count;

            var allLocalProducts = await _productRepository.GetAllAsync(workspaceId, cancellationToken);
            if (allLocalProducts.Any(x => x.Status == ProductStatus.Publishing &&
                string.IsNullOrWhiteSpace(x.ShopierProductId)))
            {
                throw new BusinessRuleException("An unresolved publishing operation must be reviewed before product sync.");
            }

            var localProducts = await _productRepository
                .GetShopierProductsAsync(
                workspaceId,
                cancellationToken);

            var productMap = localProducts.ToDictionary(
                x => x.ShopierProductId!,
                StringComparer.OrdinalIgnoreCase);

            var storeListings = await _listingRepository.GetByStoreIdAsync(
                workspaceId, context.StoreId, cancellationToken);
            var remoteListingMap = storeListings
                .Where(x => x.ExternalProductId != null)
                .ToDictionary(x => x.ExternalProductId!, StringComparer.OrdinalIgnoreCase);

            var processedIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var source in shopierProducts)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!IsValidProduct(source))
                {
                    result.Skipped++;
                    continue;
                }

                var shopierId = source.ExternalProductId.Trim();

                if (!processedIds.Add(shopierId))
                {
                    result.Skipped++;
                    continue;
                }

                if (productMap.TryGetValue(
                    shopierId, out var existingProduct))
                {
                    // Yayimlanmakta olan urunlere dokunma
                    if (existingProduct.Status ==
                            ProductStatus.Publishing ||
                        existingProduct.Status ==
                            ProductStatus.Pending ||
                        existingProduct.Status == ProductStatus.Archived)
                    {
                        result.Skipped++;
                        continue;
                    }

                    if (remoteListingMap.TryGetValue(shopierId, out var linkedListing) &&
                        linkedListing.ProductId != existingProduct.Id)
                    {
                        throw new BusinessRuleException("Remote product is linked to a different catalog product.");
                    }

                    var listing = await _listingRepository.GetByProductAndStoreAsync(
                        workspaceId, existingProduct.Id, context.StoreId, cancellationToken);

                    if (listing is not null &&
                        (listing.Status != ProductListingStatus.Published ||
                         !string.Equals(listing.ExternalProductId, shopierId, StringComparison.OrdinalIgnoreCase)))
                    {
                        result.Skipped++;
                        continue;
                    }

                    // During the legacy transition, do not overwrite catalog data
                    // when this listing has independently configured overrides.
                    if (listing is not null && HasOverrides(listing))
                    {
                        result.Skipped++;
                        continue;
                    }

                    bool productChanged =
                        ApplyProductData(existingProduct, source);

                    var existingImageIds = existingProduct.Images
                        .Select(x => x.Id)
                        .ToHashSet();

                    bool imagesChanged =
                        SyncImages(existingProduct, source);

                    var newImages = existingProduct.Images
                        .Where(x => !existingImageIds.Contains(x.Id))
                        .ToList();

                    foreach (var newImage in newImages)
                    {
                        await _productRepository.AddImageAsync(
                            workspaceId,
                            newImage,
                            cancellationToken);
                    }

                    existingProduct.LastSyncedAt =
                        DateTimeOffset.UtcNow;

                    bool listingChanged;
                    if (listing is null)
                    {
                        listing = CreateListing(existingProduct, context.StoreId, source);
                        await _listingRepository.AddAsync(workspaceId, listing, cancellationToken);
                        listingChanged = true;
                    }
                    else
                    {
                        listingChanged = ApplyListingData(listing, existingProduct, source);
                    }

                    if (productChanged || imagesChanged || listingChanged)
                    {
                        existingProduct.UpdatedAt =
                            DateTime.UtcNow;

                        result.Updated++;
                    }
                    else
                    {
                        result.Unchanged++;
                    }
                }
                else
                {
                    if (remoteListingMap.ContainsKey(shopierId))
                    {
                        throw new BusinessRuleException("Remote listing exists without a matching legacy catalog product.");
                    }

                    var product = new Product
                    {
                        WorkspaceId = workspaceId,
                        ShopierProductId = shopierId
                    };

                    ApplyProductData(product, source);
                    SyncImages(product, source);

                    product.LastSyncedAt =
                        DateTimeOffset.UtcNow;

                    product.PublishedAt =
                        product.ShopierCreatedAt?.UtcDateTime;

                    // Add both entities as one EF graph; the final SaveChanges
                    // commits the product, its images and listing together.
                    product.Listings.Add(CreateListing(product, context.StoreId, source));

                    await _productRepository.AddAsync(
                        workspaceId,
                        product,
                        cancellationToken);

                    productMap.Add(shopierId, product);

                    result.Added++;
                }
            }

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            result.CompletedAt = DateTimeOffset.UtcNow;

            return result;
        }

        // URUN DOGRULAMA

        private static bool IsValidProduct(
            MarketplaceProductDto source)
        {
            const decimal maxPrice = 9999999999999999.99m;

            return
                !string.IsNullOrWhiteSpace(source.ExternalProductId) &&
                source.ExternalProductId.Trim().Length <= 100 &&
                !string.IsNullOrWhiteSpace(source.Title) &&
                source.Title.Trim().Length <= 250 &&
                source.Price >= 0 &&
                source.Price <= maxPrice &&
                (!source.HasDiscount || source.DiscountedPrice.HasValue) &&
                (source.DiscountedPrice is null ||
                    (source.DiscountedPrice.Value >= 0 && source.DiscountedPrice.Value <= maxPrice)) &&
                source.ShippingPrice >= 0 &&
                source.ShippingPrice <= maxPrice &&
                source.Stock >= 0 &&
                source.Currency is { Length: 3 } &&
                source.Currency.All(
                    c => c >= 'A' && c <= 'Z') &&
                (source.ExternalProductUrl?.Length ?? 0) <= 2048 &&
                !string.IsNullOrWhiteSpace(source.ProductType) &&
                source.ProductType.Length <= 50 &&
                (source.ExternalStatus?.Length ?? 0) <= 50 &&
                (source.ShippingPayer?.Length ?? 0) <= 50;
        }

        // URUN ALANLARINI ESLESTIR

        private static bool ApplyProductData(
            Product product,
            MarketplaceProductDto source)
        {
            var createdAt = source.ExternalCreatedAt;
            var updatedAt = source.ExternalUpdatedAt;
            var vatPercent = source.VatPercent;
            decimal? discountedPrice = source.HasDiscount && source.DiscountedPrice.HasValue
                ? decimal.Round(source.DiscountedPrice.Value, 2) : null;
            var price = decimal.Round(source.Price, 2);
            var shippingPrice = decimal.Round(source.ShippingPrice, 2);

            var name = source.Title.Trim();

            var description =
                source.Description ?? string.Empty;

            bool changed =
                product.Name != name ||
                product.Description != description ||
                product.Price != price ||
                product.Stock != source.Stock ||
                product.Currency != source.Currency ||
                product.ShopierUrl != source.ExternalProductUrl ||
                product.ProductType != source.ProductType ||
                product.ShopierStockStatus != source.ExternalStatus ||
                product.HasDiscount != source.HasDiscount ||
                product.DiscountedPrice != discountedPrice ||
                product.ShippingPrice != shippingPrice ||
                product.VatPercent != vatPercent ||
                product.ShippingPayer != source.ShippingPayer ||
                product.DispatchDuration != source.DispatchDuration ||
                product.CustomListing != source.CustomListing ||
                product.CustomNote != source.CustomNote ||
                product.ShopierCreatedAt != createdAt ||
                product.ShopierUpdatedAt != updatedAt ||
                product.Status != ProductStatus.Published;

            product.Name = name;
            product.Description = description;
            product.Price = price;
            product.Stock = source.Stock;
            product.Currency = source.Currency;

            product.ShopierUrl = source.ExternalProductUrl;
            product.ProductType = source.ProductType;
            product.ShopierStockStatus = source.ExternalStatus;

            product.HasDiscount = source.HasDiscount;
            product.DiscountedPrice = discountedPrice;
            product.ShippingPrice = shippingPrice;
            product.VatPercent = vatPercent;

            product.ShippingPayer = source.ShippingPayer;
            product.DispatchDuration = source.DispatchDuration;

            product.CustomListing = source.CustomListing;
            product.CustomNote = source.CustomNote;

            product.ShopierCreatedAt = createdAt;
            product.ShopierUpdatedAt = updatedAt;

            product.Status = ProductStatus.Published;

            return changed;
        }

        // FOTOGRAF SENKRONIZASYONU

        private static bool SyncImages(
            Product product,
            MarketplaceProductDto source)
        {
            bool changed = false;

            var remoteImages = (source.Images ?? new())
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.ExternalMediaId) &&
                    x.ExternalMediaId.Length <= 100 &&
                    !string.IsNullOrWhiteSpace(x.Url) &&
                    x.Url.Length <= 2048 &&
                    Uri.TryCreate(
                        x.Url,
                        UriKind.Absolute,
                        out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps)
                .OrderBy(x => x.Placement)
                .GroupBy(
                    x => x.ExternalMediaId!,
                    StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First())
                .ToList();

            var imageMap = product.Images
                .Where(x => x.ShopierMediaId != null)
                .ToDictionary(
                    x => x.ShopierMediaId!,
                    StringComparer.OrdinalIgnoreCase);

            foreach (var remoteImage in remoteImages)
            {
                var fileName = GetFileName(remoteImage.Url);

                if (imageMap.TryGetValue(
                    remoteImage.ExternalMediaId!, out var image))
                {
                    if (image.RemoteUrl != remoteImage.Url ||
                        image.DisplayOrder != remoteImage.Placement ||
                        image.FileName != fileName)
                    {
                        image.RemoteUrl = remoteImage.Url;
                        image.DisplayOrder = remoteImage.Placement;
                        image.FileName = fileName;
                        image.UpdatedAt = DateTime.UtcNow;

                        changed = true;
                    }
                }
                else
                {
                    var newImage = new ProductImage
                    {
                        ProductId = product.Id,
                        ShopierMediaId = remoteImage.ExternalMediaId!,
                        FileName = fileName,
                        FilePath = null,
                        RemoteUrl = remoteImage.Url,
                        DisplayOrder = remoteImage.Placement,
                        IsMainImage = false
                    };

                    product.Images.Add(newImage);

                    imageMap.Add(remoteImage.ExternalMediaId!, newImage);

                    changed = true;
                }
            }

            // Mevcut ana fotografi koru.
            // Ana fotograf yoksa ilk gecerli Shopier
            // fotografini ana fotograf olarak belirle.

            if (!product.Images.Any(x => x.IsMainImage) &&
                remoteImages.Count > 0)
            {
                var firstImage = imageMap[remoteImages[0].ExternalMediaId!];

                firstImage.IsMainImage = true;
                firstImage.UpdatedAt = DateTime.UtcNow;

                changed = true;
            }

            return changed;
        }

        // DOSYA ADINI URL'DEN AL

        private static string GetFileName(string url)
        {
            if (Uri.TryCreate(
                url, UriKind.Absolute, out var uri))
            {
                var fileName = Path.GetFileName(
                    uri.AbsolutePath);

                if (!string.IsNullOrWhiteSpace(fileName) &&
                    fileName.Length <= 255)
                {
                    return fileName;
                }
            }

            return "image";
        }

        private static bool HasOverrides(ProductListing listing) =>
            listing.TitleOverride is not null || listing.DescriptionOverride is not null ||
            listing.PriceOverride.HasValue || listing.StockOverride.HasValue ||
            listing.CurrencyOverride is not null;

        private static ProductListing CreateListing(Product product, Guid storeId, MarketplaceProductDto source)
        {
            var listing = new ProductListing
            {
                WorkspaceId = product.WorkspaceId,
                ProductId = product.Id,
                Product = product,
                StoreId = storeId
            };
            ApplyListingData(listing, product, source);
            return listing;
        }

        private static bool ApplyListingData(ProductListing listing, Product product, MarketplaceProductDto source)
        {
            var publishedAt = listing.PublishedAt ??
                (product.PublishedAt.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(product.PublishedAt.Value, DateTimeKind.Utc))
                    : source.ExternalCreatedAt);

            bool changed = listing.ExternalProductId != source.ExternalProductId.Trim() ||
                listing.ExternalProductUrl != source.ExternalProductUrl ||
                listing.Status != ProductListingStatus.Published ||
                listing.PublishedAt != publishedAt ||
                listing.ExternalCreatedAt != source.ExternalCreatedAt ||
                listing.ExternalUpdatedAt != source.ExternalUpdatedAt ||
                listing.LastPublishError is not null;

            listing.ExternalProductId = source.ExternalProductId.Trim();
            listing.ExternalProductUrl = source.ExternalProductUrl;
            listing.Status = ProductListingStatus.Published;
            listing.PublishedAt = publishedAt;
            listing.ExternalCreatedAt = source.ExternalCreatedAt;
            listing.ExternalUpdatedAt = source.ExternalUpdatedAt;
            listing.LastSyncedAt = DateTimeOffset.UtcNow;
            listing.LastPublishError = null;
            if (changed) listing.UpdatedAt = DateTime.UtcNow;
            return changed;
        }

        private static async Task<SyncResultDto> RunLockedAsync(
            Func<Task<SyncResultDto>> action, CancellationToken cancellationToken)
        {
            await SyncLock.WaitAsync(cancellationToken);
            try { return await action(); }
            finally { SyncLock.Release(); }
        }
    }
}
