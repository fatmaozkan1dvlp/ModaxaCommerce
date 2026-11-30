using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interface.Repositories;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Services
{
    public class ProductImageService : IProductImageService
    {
        private readonly IProductRepository _productRepository;

        private const int MaxImageCount = 5;

        private static readonly SemaphoreSlim ImageLock =
            new(1, 1);

        public ProductImageService(
            IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        // FOTOGRAFLARI LISTELE

        public async Task<IReadOnlyList<ProductImageDto>?>
            GetAllAsync(
                Guid productId,
                CancellationToken cancellationToken = default)
        {
            var product = await _productRepository
                .GetByIdAsync(productId, cancellationToken);

            if (product is null)
                return null;

            return product.Images
                .OrderBy(x => x.DisplayOrder)
                .Select(MapToDto)
                .ToList();
        }

        // FOTOGRAF EKLE

        public async Task<ProductImageDto?> AddAsync(
            Guid productId,
            AddProductImageDto dto,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await _productRepository
                    .GetByIdAsync(productId, cancellationToken);

                if (product is null)
                    return null;

                EnsureEditable(product);

                if (product.Images.Count >= MaxImageCount)
                {
                    throw new BusinessRuleException(
                        "Product cannot contain more than five images.");
                }

                var url = dto.RemoteUrl?.Trim();

                if (string.IsNullOrWhiteSpace(url) ||
                    url.Length > 2048 ||
                    !Uri.TryCreate(
                        url,
                        UriKind.Absolute,
                        out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps ||
                    !string.IsNullOrEmpty(uri.UserInfo))
                {
                    throw new BusinessRuleException(
                        "Image URL must be a valid HTTPS URL.");
                }

                if (product.Images.Any(x =>
                    string.Equals(
                        x.RemoteUrl,
                        url,
                        StringComparison.Ordinal)))
                {
                    throw new BusinessRuleException(
                        "This image already exists.");
                }

                var fileName = Path.GetFileName(
                    uri.AbsolutePath);

                if (string.IsNullOrWhiteSpace(fileName) ||
                    fileName.Length > 255)
                {
                    fileName = "image";
                }

                var image = new ProductImage
                {
                    ProductId = product.Id,
                    FileName = fileName,
                    FilePath = null,
                    RemoteUrl = url,

                    DisplayOrder = product.Images.Count == 0
                        ? 1
                        : product.Images.Max(
                            x => x.DisplayOrder) + 1,

                    IsMainImage = !product.Images.Any(
                        x => x.IsMainImage)
                };

                await _productRepository.AddImageAsync(image, cancellationToken);
                product.UpdatedAt = DateTime.UtcNow;

                await _productRepository.SaveChangesAsync(
                    cancellationToken);

                return MapToDto(image);
            }
            finally
            {
                ImageLock.Release();
            }
        }

        // FOTOGRAF SIL

        public async Task<bool> DeleteAsync(
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await _productRepository
                    .GetByIdAsync(productId, cancellationToken);

                if (product is null)
                    return false;

                EnsureEditable(product);

                var image = product.Images
                    .FirstOrDefault(x => x.Id == imageId);

                if (image is null)
                    return false;

                var wasMainImage = image.IsMainImage;

                product.Images.Remove(image);

                var orderedImages = product.Images
                    .OrderBy(x => x.DisplayOrder)
                    .ToList();

                for (int i = 0; i < orderedImages.Count; i++)
                {
                    orderedImages[i].DisplayOrder = i + 1;
                    orderedImages[i].UpdatedAt = DateTime.UtcNow;
                }

                product.UpdatedAt = DateTime.UtcNow;

                await _productRepository.SaveChangesAsync(
                    cancellationToken);

                if (wasMainImage && orderedImages.Count > 0)
                {
                    orderedImages[0].IsMainImage = true;
                    orderedImages[0].UpdatedAt = DateTime.UtcNow;

                    await _productRepository.SaveChangesAsync(
                        CancellationToken.None);
                }

                return true;
            }
            finally
            {
                ImageLock.Release();
            }
        }

        // ANA FOTOGRAF BELIRLE

        public async Task<bool> SetMainImageAsync(
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await _productRepository
                    .GetByIdAsync(productId, cancellationToken);

                if (product is null)
                    return false;

                EnsureEditable(product);

                var selectedImage = product.Images
                    .FirstOrDefault(x => x.Id == imageId);

                if (selectedImage is null)
                    return false;

                if (selectedImage.IsMainImage)
                    return true;

                foreach (var image in product.Images)
                {
                    if (image.IsMainImage)
                    {
                        image.IsMainImage = false;
                        image.UpdatedAt = DateTime.UtcNow;
                    }
                }

                // Unique index cakismasini onlemek icin
                // eski ana fotograf durumunu once kaydet.

                await _productRepository.SaveChangesAsync(
                    cancellationToken);

                selectedImage.IsMainImage = true;
                selectedImage.UpdatedAt = DateTime.UtcNow;

                product.UpdatedAt = DateTime.UtcNow;

                await _productRepository.SaveChangesAsync(
                    CancellationToken.None);

                return true;
            }
            finally
            {
                ImageLock.Release();
            }
        }

        // FOTOGRAFLARI SIRALA

        public async Task<bool> ReorderAsync(
            Guid productId,
            IReadOnlyList<Guid> imageIds,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await _productRepository
                    .GetByIdAsync(productId, cancellationToken);

                if (product is null)
                    return false;

                EnsureEditable(product);

                if (imageIds.Count != product.Images.Count ||
                    imageIds.Distinct().Count() != imageIds.Count)
                {
                    throw new BusinessRuleException(
                        "Image order must contain every image exactly once.");
                }

                var imageMap = product.Images
                    .ToDictionary(x => x.Id);

                if (imageIds.Any(id => !imageMap.ContainsKey(id)))
                {
                    throw new BusinessRuleException(
                        "Invalid image ID in image order.");
                }

                for (int i = 0; i < imageIds.Count; i++)
                {
                    var image = imageMap[imageIds[i]];

                    image.DisplayOrder = i + 1;
                    image.UpdatedAt = DateTime.UtcNow;
                }

                product.UpdatedAt = DateTime.UtcNow;

                await _productRepository.SaveChangesAsync(
                    cancellationToken);

                return true;
            }
            finally
            {
                ImageLock.Release();
            }
        }

        // URUN DUZENLEME KONTROLU

        private static void EnsureEditable(Product product)
        {
            if (product.Status != ProductStatus.Draft ||
                !string.IsNullOrWhiteSpace(
                    product.ShopierProductId))
            {
                throw new BusinessRuleException(
                    "Only local draft product images can be modified.");
            }
        }

        // DTO DONUSUMU

        private static ProductImageDto MapToDto(
            ProductImage image)
        {
            return new ProductImageDto
            {
                Id = image.Id,
                FileName = image.FileName,
                RemoteUrl = image.RemoteUrl,
                DisplayOrder = image.DisplayOrder,
                IsMainImage = image.IsMainImage
            };
        }
    }
}
