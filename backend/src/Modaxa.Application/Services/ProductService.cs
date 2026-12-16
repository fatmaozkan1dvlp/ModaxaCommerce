using System.ComponentModel.DataAnnotations;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Application.Services
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IWorkspaceAuthorizationService _authorization;

        public ProductService(
            IProductRepository productRepository,
            ICategoryRepository categoryRepository,
            IWorkspaceAuthorizationService authorization)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _authorization = authorization;
        }

        public async Task<IReadOnlyList<ProductDto>> GetAllAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ViewProducts,
                cancellationToken);

            var products = await _productRepository.GetAllAsync(
                workspaceId,
                cancellationToken);

            return products.Select(MapToDto).ToList();
        }

        public async Task<ProductDto?> GetByIdAsync(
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

            var product = await _productRepository.GetByIdAsync(
                workspaceId,
                productId,
                cancellationToken);

            return product is null
                ? null
                : MapToDto(product);
        }

        public async Task<ProductDto> CreateAsync(
            Guid workspaceId,
            Guid userId,
            CreateProductDto request,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageProducts,
                cancellationToken);

            ValidateRequest(request);

            await ValidateCategoryAsync(
                workspaceId,
                request.CategoryId,
                cancellationToken);

            var product = new Product
            {
                WorkspaceId = workspaceId,
                Name = request.Name.Trim(),
                Description = request.Description?.Trim()
                    ?? string.Empty,
                SKU = NormalizeSku(request.SKU),
                Price = Math.Round(
                    request.Price,
                    2,
                    MidpointRounding.AwayFromZero),
                Stock = request.Stock,
                Currency = request.Currency.Trim().ToUpperInvariant(),
                CategoryId = request.CategoryId,
                Status = ProductStatus.Draft,
                CreatedAt = DateTime.UtcNow
            };

            await _productRepository.AddAsync(
                workspaceId,
                product,
                cancellationToken);

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            var createdProduct = await _productRepository.GetByIdAsync(
                workspaceId,
                product.Id,
                cancellationToken);

            return MapToDto(createdProduct ?? product);
        }

        public async Task<bool> UpdateAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            UpdateProductDto request,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageProducts,
                cancellationToken);

            var product = await _productRepository.GetByIdAsync(
                workspaceId,
                productId,
                cancellationToken);

            if (product is null)
                return false;

            EnsureEditable(product);

            ValidateRequest(request);

            await ValidateCategoryAsync(
                workspaceId,
                request.CategoryId,
                cancellationToken);

            product.Name = request.Name.Trim();

            product.Description = request.Description?.Trim()
                ?? string.Empty;

            product.SKU = NormalizeSku(request.SKU);

            product.Price = Math.Round(
                request.Price,
                2,
                MidpointRounding.AwayFromZero);

            product.Stock = request.Stock;

            product.Currency = request.Currency
                .Trim()
                .ToUpperInvariant();

            product.CategoryId = request.CategoryId;

            product.UpdatedAt = DateTime.UtcNow;

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageProducts,
                cancellationToken);

            var product = await _productRepository.GetByIdAsync(
                workspaceId,
                productId,
                cancellationToken);

            if (product is null)
                return false;

            EnsureEditable(product);

            if (product.Status == ProductStatus.Published ||
                !string.IsNullOrWhiteSpace(product.ShopierProductId))
            {
                throw new BusinessRuleException(
                    "Published products cannot be deleted locally.");
            }

            _productRepository.Delete(product);

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        private async Task ValidateCategoryAsync(
            Guid workspaceId,
            Guid? categoryId,
            CancellationToken cancellationToken)
        {
            if (!categoryId.HasValue)
                return;

            var exists = await _categoryRepository.ExistsAsync(
                workspaceId,
                categoryId.Value,
                cancellationToken);

            if (!exists)
            {
                throw new BusinessRuleException(
                    "Invalid category.");
            }
        }

        private static void EnsureEditable(Product product)
        {
            if (product.Status == ProductStatus.Pending ||
                product.Status == ProductStatus.Publishing)
            {
                throw new BusinessRuleException(
                    "Product cannot be modified during publishing.");
            }

            if (product.Status == ProductStatus.Published ||
                !string.IsNullOrWhiteSpace(product.ShopierProductId))
            {
                throw new BusinessRuleException(
                    "Published products cannot be modified locally.");
            }
        }

        private static string? NormalizeSku(string? sku)
        {
            return string.IsNullOrWhiteSpace(sku)
                ? null
                : sku.Trim();
        }

        private static void ValidateRequest(object request)
        {
            var results = new List<ValidationResult>();

            var isValid = Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                results,
                validateAllProperties: true);

            if (!isValid)
            {
                throw new BusinessRuleException(
                    string.Join(
                        " ",
                        results.Select(x => x.ErrorMessage)));
            }
        }

        private static ProductDto MapToDto(Product product)
        {
            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                SKU = product.SKU,
                Price = product.Price,
                Stock = product.Stock,
                Currency = product.Currency,
                Status = product.Status,
                ShopierProductId = product.ShopierProductId,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt,

                Images = product.Images
                    .OrderBy(x => x.DisplayOrder)
                    .Select(x => new ProductImageDto
                    {
                        Id = x.Id,
                        FileName = x.FileName,
                        RemoteUrl = x.RemoteUrl,
                        DisplayOrder = x.DisplayOrder,
                        IsMainImage = x.IsMainImage
                    })
                    .ToList()
            };
        }
    }
}
