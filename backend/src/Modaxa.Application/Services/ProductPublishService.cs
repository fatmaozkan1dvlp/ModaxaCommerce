using Modaxa.Application.DTOs.Products;
using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Services
{
    public class ProductPublishService : IProductPublishService
    {
        private readonly IProductRepository _productRepository;
        private readonly IShopierClient _shopierClient;
        private readonly ILegacyShopierAccessService _shopierAccess;

        private static readonly SemaphoreSlim PublishLock =
            new(1, 1);

        public ProductPublishService(
            IProductRepository productRepository,
            IShopierClient shopierClient,
            ILegacyShopierAccessService shopierAccess)
        {
            _productRepository = productRepository;
            _shopierClient = shopierClient;
            _shopierAccess = shopierAccess;
        }


        public async Task<ProductPublishResultDto?> PublishAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            await PublishLock.WaitAsync(cancellationToken);

            try
            {
                await _shopierAccess.EnsureAccessAsync(
                    workspaceId,
                    userId,
                    cancellationToken);

                return await PublishInternalAsync(
                    workspaceId,
                    productId,
                    cancellationToken);
            }
            finally
            {
                PublishLock.Release();
            }
        }


        private async Task<ProductPublishResultDto?>
            PublishInternalAsync(
            Guid workspaceId,
            Guid productId,
            CancellationToken cancellationToken)
        {
            var product = await _productRepository
                .GetByIdAsync(
                    workspaceId,
                    productId,
                    cancellationToken);

            if (product is null)
            {
                return null;
            }

            ValidateProduct(product);

            var request = CreateShopierRequest(product);

            // API isteginden once durumu kaydet
            product.Status = ProductStatus.Publishing;
            product.LastPublishError = null;
            product.UpdatedAt = DateTime.UtcNow;

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            ShopierProductDto response;

            try
            {
                response = await _shopierClient
                    .CreateProductAsync(
                        request,
                        cancellationToken);
            }
            catch (Exception)
            {
                // Urunun Shopier'de olusup olusmadigi
                // kesin olarak bilinmiyor.
                // Otomatik tekrar gonderme yapilmaz.

                product.LastPublishError =
                    "Shopier publish result requires verification.";

                product.UpdatedAt = DateTime.UtcNow;

                await _productRepository.SaveChangesAsync(
                    CancellationToken.None);

                return new ProductPublishResultDto
                {
                    ProductId = product.Id,
                    Success = false,
                    RequiresReview = true,
                    Status = product.Status,
                    Message = product.LastPublishError
                };
            }


            product.ShopierProductId = response.Id;
            product.ShopierUrl = response.Url;
            product.ShopierStockStatus = response.StockStatus;

            product.ProductType = response.Type;
            product.Stock = response.StockQuantity;
            product.Currency = response.PriceData.Currency;
            product.Price = response.PriceData.Price;

            product.HasDiscount = response.PriceData.Discount;

            product.DiscountedPrice = response.PriceData.Discount
                ? response.PriceData.DiscountedPrice
                : null;

            product.ShippingPrice = response.PriceData.ShippingPrice;
            product.ShippingPayer = response.ShippingPayer;
            product.DispatchDuration = response.DispatchDuration;
            product.CustomListing = response.CustomListing;
            product.CustomNote = response.CustomNote;

            product.ShopierCreatedAt =
                ParseShopierDate(response.DateCreated);

            product.ShopierUpdatedAt =
                ParseShopierDate(response.DateUpdated);

            product.LastSyncedAt = DateTimeOffset.UtcNow;

            SyncPublishedImages(product, response);


            product.Status = ProductStatus.Published;
            product.PublishedAt = DateTime.UtcNow;
            product.UpdatedAt = DateTime.UtcNow;
            product.LastPublishError = null;

            // Istek iptal edilse bile basarili uzak
            // islem sonucunu yerel veritabanina kaydet
            await _productRepository.SaveChangesAsync(
                CancellationToken.None);

            return new ProductPublishResultDto
            {
                ProductId = product.Id,
                Success = true,
                RequiresReview = false,
                ShopierProductId = product.ShopierProductId,
                ShopierUrl = product.ShopierUrl,
                Status = product.Status,
                PublishedAt = product.PublishedAt,
                Message = "Product published successfully."
            };
        }

        private static void ValidateProduct(Product product)
        {
            if (!string.IsNullOrWhiteSpace(
                product.ShopierProductId))
            {
                throw new BusinessRuleException(
                    "Product is already linked to Shopier.");
            }

            if (product.Status != ProductStatus.Draft)
            {
                throw new BusinessRuleException(
                    "Only draft products can be published.");
            }

            if (string.IsNullOrWhiteSpace(product.Name) ||
                product.Name.Length > 250)
            {
                throw new BusinessRuleException(
                    "Product name is invalid.");
            }

            if (product.Price <= 0)
            {
                throw new BusinessRuleException(
                    "Product price must be greater than zero.");
            }

            if (product.Stock < 0)
            {
                throw new BusinessRuleException(
                    "Product stock cannot be negative.");
            }

            if (product.Currency != "TRY")
            {
                throw new BusinessRuleException(
                    "Only TRY currency is currently supported.");
            }

            if (product.ProductType != "physical")
            {
                throw new BusinessRuleException(
                    "Only physical products are currently supported.");
            }

            if (product.Images.Count == 0)
            {
                throw new BusinessRuleException(
                    "Product must contain at least one image.");
            }

            if (product.Images.Count > 5)
            {
                throw new BusinessRuleException(
                    "Product cannot contain more than five images.");
            }

            foreach (var image in product.Images)
            {
                if (string.IsNullOrWhiteSpace(image.RemoteUrl) ||
                    !Uri.TryCreate(
                        image.RemoteUrl,
                        UriKind.Absolute,
                        out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps)
                {
                    throw new BusinessRuleException(
                        "All product images must have valid HTTPS URLs.");
                }
            }
        }

        private static ShopierCreateProductDto CreateShopierRequest(
            Product product)
        {
            var media = product.Images
                .OrderByDescending(x => x.IsMainImage)
                .ThenBy(x => x.DisplayOrder)
                .Select((image, index) =>
                    new ShopierCreateMediaDto
                    {
                        Type = "image",
                        Url = image.RemoteUrl!,
                        Placement = index + 1
                    })
                .ToList();

            return new ShopierCreateProductDto
            {
                Title = product.Name,
                Description = product.Description,
                Type = product.ProductType,

                Media = media,

                PriceData = new ShopierCreatePriceDataDto
                {
                    Currency = product.Currency,
                    Price = product.Price
                },

                StockQuantity = product.Stock,
                ShippingPayer = "sellerPays",
                DispatchDuration = 3,
                CustomListing = false
            };
        }


        private static DateTimeOffset? ParseShopierDate(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            value = System.Text.RegularExpressions.Regex.Replace(
                value,
                @"([+-]\d{2})(\d{2})$",
                "$1:$2");

            if (DateTimeOffset.TryParse(
                value,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var result))
            {
                return result;
            }

            return null;
        }


        private static void SyncPublishedImages(
            Product product,
            ShopierProductDto response)
        {
            var localImages = product.Images
                .OrderByDescending(x => x.IsMainImage)
                .ThenBy(x => x.DisplayOrder)
                .ToList();

            var remoteImages = response.Media
                .Where(x => x.Type == "image")
                .OrderBy(x => x.Placement)
                .ToList();

            if (localImages.Count != remoteImages.Count)
                return;

            var expectedPlacements = Enumerable.Range(
                1, localImages.Count);

            if (!remoteImages.Select(x => x.Placement)
                .SequenceEqual(expectedPlacements))
            {
                return;
            }

            if (remoteImages.Any(x =>
                string.IsNullOrWhiteSpace(x.Id) ||
                x.Id.Length > 100 ||
                string.IsNullOrWhiteSpace(x.Url) ||
                x.Url.Length > 2048 ||
                !Uri.TryCreate(
                    x.Url, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps))
            {
                return;
            }

            if (remoteImages.Select(x => x.Id)
                .Distinct().Count() != remoteImages.Count)
            {
                return;
            }

            for (int i = 0; i < localImages.Count; i++)
            {
                var localImage = localImages[i];
                var remoteImage = remoteImages[i];

                localImage.ShopierMediaId = remoteImage.Id;
                localImage.RemoteUrl = remoteImage.Url;
                localImage.DisplayOrder = i + 1;

                localImage.UpdatedAt = DateTime.UtcNow;
            }
        }

    }
}
