using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Modaxa.Application.Services
{
    public class ShopierSyncService : IShopierSyncService
    {

        private readonly IShopierClient _shopierClient;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IProductRepository _productRepository;
        private readonly ILegacyShopierAccessService _shopierAccess;

        public ShopierSyncService(
            IShopierClient shopierClient,
            ICategoryRepository categoryRepository,
            IProductRepository productRepository,
            ILegacyShopierAccessService shopierAccess)
        {
            _shopierClient = shopierClient;
            _categoryRepository = categoryRepository;
            _productRepository = productRepository;
            _shopierAccess = shopierAccess;
        }


        // KATEGORI SENKRONIZASYONU

        public async Task<SyncResultDto> SyncCategoriesAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var result = new SyncResultDto
            {
                StartedAt = DateTimeOffset.UtcNow
            };

            var shopierCategories = await _shopierClient
                .GetCategoriesAsync(cancellationToken);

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

                var shopierId = source.Id?.Trim();
                var title = source.Title?.Trim();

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

        public async Task<SyncResultDto> SyncProductsAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var result = new SyncResultDto
            {
                StartedAt = DateTimeOffset.UtcNow
            };

            var shopierProducts = await _shopierClient
                .GetProductsAsync(cancellationToken);

            result.TotalReceived = shopierProducts.Count;

            var localProducts = await _productRepository
                .GetShopierProductsAsync(
                workspaceId,
                cancellationToken);

            var productMap = localProducts.ToDictionary(
                x => x.ShopierProductId!,
                StringComparer.OrdinalIgnoreCase);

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

                var shopierId = source.Id.Trim();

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
                            ProductStatus.Pending)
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

                    if (productChanged || imagesChanged)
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
            ShopierProductDto source)
        {
            const decimal maxPrice = 9999999999999999.99m;

            return
                !string.IsNullOrWhiteSpace(source.Id) &&
                source.Id.Trim().Length <= 100 &&
                !string.IsNullOrWhiteSpace(source.Title) &&
                source.Title.Trim().Length <= 250 &&
                source.PriceData != null &&
                source.PriceData.Price >= 0 &&
                source.PriceData.Price <= maxPrice &&
                source.PriceData.DiscountedPrice >= 0 &&
                source.PriceData.DiscountedPrice <= maxPrice &&
                source.PriceData.ShippingPrice >= 0 &&
                source.PriceData.ShippingPrice <= maxPrice &&
                source.StockQuantity >= 0 &&
                source.PriceData.Currency is { Length: 3 } &&
                source.PriceData.Currency.All(
                    c => c >= 'A' && c <= 'Z') &&
                (source.Url?.Length ?? 0) <= 2048 &&
                (source.Type?.Length ?? 0) <= 50 &&
                (source.StockStatus?.Length ?? 0) <= 50 &&
                (source.ShippingPayer?.Length ?? 0) <= 50;
        }

        // URUN ALANLARINI ESLESTIR

        private static bool ApplyProductData(
            Product product,
            ShopierProductDto source)
        {
            var priceData = source.PriceData;

            var createdAt = ParseShopierDate(
                source.DateCreated);

            var updatedAt = ParseShopierDate(
                source.DateUpdated);

            var vatPercent = ParseVatPercent(
                priceData.VatPercent);

            decimal? discountedPrice = priceData.Discount
                ? decimal.Round(priceData.DiscountedPrice, 2)
                : null;

            var price = decimal.Round(priceData.Price, 2);

            var shippingPrice =
                decimal.Round(priceData.ShippingPrice, 2);

            var name = source.Title.Trim();

            var description =
                source.Description ?? string.Empty;

            bool changed =
                product.Name != name ||
                product.Description != description ||
                product.Price != price ||
                product.Stock != source.StockQuantity ||
                product.Currency != priceData.Currency ||
                product.ShopierUrl != source.Url ||
                product.ProductType != source.Type ||
                product.ShopierStockStatus != source.StockStatus ||
                product.HasDiscount != priceData.Discount ||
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
            product.Stock = source.StockQuantity;
            product.Currency = priceData.Currency;

            product.ShopierUrl = source.Url;
            product.ProductType = source.Type;
            product.ShopierStockStatus = source.StockStatus;

            product.HasDiscount = priceData.Discount;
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
            ShopierProductDto source)
        {
            bool changed = false;

            var remoteImages = (source.Media ?? new())
                .Where(x =>
                    string.Equals(
                        x.Type,
                        "image",
                        StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(x.Id) &&
                    x.Id.Length <= 100 &&
                    !string.IsNullOrWhiteSpace(x.Url) &&
                    x.Url.Length <= 2048 &&
                    Uri.TryCreate(
                        x.Url,
                        UriKind.Absolute,
                        out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps)
                .OrderBy(x => x.Placement)
                .GroupBy(
                    x => x.Id,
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
                    remoteImage.Id, out var image))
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
                        ShopierMediaId = remoteImage.Id,
                        FileName = fileName,
                        FilePath = null,
                        RemoteUrl = remoteImage.Url,
                        DisplayOrder = remoteImage.Placement,
                        IsMainImage = false
                    };

                    product.Images.Add(newImage);

                    imageMap.Add(remoteImage.Id, newImage);

                    changed = true;
                }
            }

            // Mevcut ana fotografi koru.
            // Ana fotograf yoksa ilk gecerli Shopier
            // fotografini ana fotograf olarak belirle.

            if (!product.Images.Any(x => x.IsMainImage) &&
                remoteImages.Count > 0)
            {
                var firstImage = imageMap[remoteImages[0].Id];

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

        // SHOPIER TARIH FORMATINI DONUSTUR

        private static DateTimeOffset? ParseShopierDate(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            value = value.Trim();

            // +0300 formatini +03:00 formatina cevir
            if (value.Length >= 5 &&
                (value[^5] == '+' || value[^5] == '-') &&
                value[^4..].All(char.IsDigit))
            {
                value = value.Insert(value.Length - 2, ":");
            }

            if (DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
            {
                return date;
            }

            return null;
        }

        // KDV DEGERINI DONUSTUR

        private static decimal? ParseVatPercent(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            if (decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var vat) &&
                vat >= 0 &&
                vat <= 100)
            {
                return decimal.Round(vat, 2);
            }

            return null;
        }
    }
}
