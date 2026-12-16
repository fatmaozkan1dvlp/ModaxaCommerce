using Modaxa.Application.DTOs.Products;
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
    public class ProductImageService : IProductImageService
    {
        private readonly IProductRepository _repository;
        private readonly IWorkspaceAuthorizationService _authorization;

        private const int MaxImages = 5;

        private static readonly SemaphoreSlim ImageLock =
            new(1, 1);

        public ProductImageService(
            IProductRepository repository,
            IWorkspaceAuthorizationService authorization)
        {
            _repository = repository;
            _authorization = authorization;
        }

        public async Task<IReadOnlyList<ProductImageDto>> GetAllAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ViewProducts,
                cancellationToken);

            var product = await GetProductAsync(
                workspaceId,
                productId,
                cancellationToken);

            return product.Images
                .OrderBy(x => x.DisplayOrder)
                .Select(MapToDto)
                .ToList();
        }

        public async Task<ProductImageDto> AddAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            string remoteUrl,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await GetEditableProductAsync(
                    workspaceId,
                    userId,
                    productId,
                    cancellationToken);

                remoteUrl = remoteUrl?.Trim() ?? string.Empty;

                if (remoteUrl.Length > 2048 ||
                    !Uri.TryCreate(
                        remoteUrl,
                        UriKind.Absolute,
                        out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps ||
                    string.IsNullOrWhiteSpace(uri.Host) ||
                    !string.IsNullOrEmpty(uri.UserInfo))
                {
                    throw new BusinessRuleException(
                        "A valid HTTPS image URL is required.");
                }

                if (product.Images.Count >= MaxImages)
                {
                    throw new BusinessRuleException(
                        "Maximum image count is 5.");
                }

                if (product.Images.Any(x =>
                    string.Equals(
                        x.RemoteUrl,
                        remoteUrl,
                        StringComparison.Ordinal)))
                {
                    throw new BusinessRuleException(
                        "Image already exists.");
                }

                var fileName = Path.GetFileName(uri.AbsolutePath);

                if (string.IsNullOrWhiteSpace(fileName) ||
                    fileName.Length > 255)
                {
                    fileName = $"{Guid.NewGuid():N}.jpg";
                }

                var displayOrder = product.Images.Count == 0
                    ? 1
                    : product.Images.Max(x => x.DisplayOrder) + 1;

                var image = new ProductImage
                {
                    Id = Guid.NewGuid(),
                    ProductId = product.Id,
                    FileName = fileName,
                    RemoteUrl = remoteUrl,
                    DisplayOrder = displayOrder,
                    IsMainImage = !product.Images.Any(
                        x => x.IsMainImage),
                    CreatedAt = DateTime.UtcNow
                };

                await _repository.AddImageAsync(
                    workspaceId,
                    image,
                    cancellationToken);

                product.UpdatedAt = DateTime.UtcNow;

                await _repository.SaveChangesAsync(
                    cancellationToken);

                return MapToDto(image);
            }
            finally
            {
                ImageLock.Release();
            }
        }

        public async Task<bool> DeleteAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await GetEditableProductAsync(
                    workspaceId,
                    userId,
                    productId,
                    cancellationToken);

                var image = product.Images
                    .SingleOrDefault(x => x.Id == imageId);

                if (image is null)
                    return false;

                var wasMainImage = image.IsMainImage;

                product.Images.Remove(image);

                product.UpdatedAt = DateTime.UtcNow;

                await _repository.SaveChangesAsync(
                    cancellationToken);

                var remainingImages = product.Images
                    .OrderBy(x => x.DisplayOrder)
                    .ToList();

                for (var i = 0; i < remainingImages.Count; i++)
                {
                    remainingImages[i].DisplayOrder = i + 1;
                    remainingImages[i].UpdatedAt = DateTime.UtcNow;
                }

                if (wasMainImage && remainingImages.Count > 0)
                {
                    remainingImages[0].IsMainImage = true;
                }

                await _repository.SaveChangesAsync(
                    cancellationToken);

                return true;
            }
            finally
            {
                ImageLock.Release();
            }
        }

        public async Task<bool> SetMainImageAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await GetEditableProductAsync(
                    workspaceId,
                    userId,
                    productId,
                    cancellationToken);

                var image = product.Images
                    .SingleOrDefault(x => x.Id == imageId);

                if (image is null)
                    return false;

                if (image.IsMainImage)
                    return true;

                foreach (var currentImage in product.Images
                    .Where(x => x.IsMainImage))
                {
                    currentImage.IsMainImage = false;
                    currentImage.UpdatedAt = DateTime.UtcNow;
                }

                await _repository.SaveChangesAsync(
                    cancellationToken);

                image.IsMainImage = true;
                image.UpdatedAt = DateTime.UtcNow;

                product.UpdatedAt = DateTime.UtcNow;

                await _repository.SaveChangesAsync(
                    cancellationToken);

                return true;
            }
            finally
            {
                ImageLock.Release();
            }
        }

        public async Task<bool> ReorderAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            IReadOnlyList<Guid> imageIds,
            CancellationToken cancellationToken = default)
        {
            await ImageLock.WaitAsync(cancellationToken);

            try
            {
                var product = await GetEditableProductAsync(
                    workspaceId,
                    userId,
                    productId,
                    cancellationToken);

                if (imageIds is null ||
                    imageIds.Count != product.Images.Count ||
                    imageIds.Distinct().Count() != imageIds.Count)
                {
                    throw new BusinessRuleException(
                        "Invalid image order.");
                }

                var images = product.Images
                    .ToDictionary(x => x.Id);

                if (imageIds.Any(id => !images.ContainsKey(id)))
                {
                    throw new BusinessRuleException(
                        "Invalid image order.");
                }

                for (var i = 0; i < imageIds.Count; i++)
                {
                    var image = images[imageIds[i]];

                    image.DisplayOrder = i + 1;
                    image.UpdatedAt = DateTime.UtcNow;
                }

                product.UpdatedAt = DateTime.UtcNow;

                await _repository.SaveChangesAsync(
                    cancellationToken);

                return true;
            }
            finally
            {
                ImageLock.Release();
            }
        }

        private async Task<Product> GetProductAsync(
            Guid workspaceId,
            Guid productId,
            CancellationToken cancellationToken)
        {
            var product = await _repository.GetByIdAsync(
                workspaceId,
                productId,
                cancellationToken);

            return product ?? throw new KeyNotFoundException(
                "Product not found.");
        }

        private async Task<Product> GetEditableProductAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageProducts,
                cancellationToken);

            var product = await GetProductAsync(
                workspaceId,
                productId,
                cancellationToken);

            if (product.Status != ProductStatus.Draft ||
                !string.IsNullOrWhiteSpace(product.ShopierProductId))
            {
                throw new BusinessRuleException(
                    "Only local draft product images can be modified.");
            }

            return product;
        }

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
