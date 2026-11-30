using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interface.Repositories;
using Modaxa.Application.Interface.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.Services
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductService(
            IProductRepository productRepository,
            ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        public async Task<IReadOnlyList<ProductDto>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            var products = await _productRepository
                .GetAllAsync(cancellationToken);

            return products.Select(MapToDto).ToList();
        }

        public async Task<ProductDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var product = await _productRepository
                .GetByIdAsync(id, cancellationToken);

            return product is null
                ? null
                : MapToDto(product);
        }

        public async Task<ProductDto> CreateAsync(
            CreateProductDto dto,
            CancellationToken cancellationToken = default)
        {
            ValidateProduct(dto);

            await ValidateCategoryAsync(
                dto.CategoryId,
                cancellationToken);

            var product = new Product
            {
                Name = dto.Name.Trim(),
                Description = dto.Description.Trim(),
                SKU = dto.SKU?.Trim(),
                Price = dto.Price,
                Stock = dto.Stock,
                Currency = dto.Currency,
                CategoryId = dto.CategoryId,
                Status = ProductStatus.Draft
            };

            await _productRepository.AddAsync(
                product,
                cancellationToken);

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            var savedProduct = await _productRepository
                .GetByIdAsync(product.Id, cancellationToken);

            return MapToDto(savedProduct ?? product);
        }

        public async Task<bool> UpdateAsync(
            Guid id,
            UpdateProductDto dto,
            CancellationToken cancellationToken = default)
        {
            var product = await _productRepository
                .GetByIdAsync(id, cancellationToken);

            if (product is null)
                return false;

            EnsureEditable(product);

            ValidateProduct(dto);

            await ValidateCategoryAsync(
                dto.CategoryId,
                cancellationToken);

            product.Name = dto.Name.Trim();
            product.Description = dto.Description.Trim();
            product.SKU = dto.SKU?.Trim();
            product.Price = dto.Price;
            product.Stock = dto.Stock;
            product.Currency = dto.Currency;
            product.CategoryId = dto.CategoryId;
            product.UpdatedAt = DateTime.UtcNow;

            _productRepository.Update(product);

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var product = await _productRepository
                .GetByIdAsync(id, cancellationToken);

            if (product is null)
                return false;

            EnsureEditable(product);

            if (product.ShopierProductId is not null ||
                product.Status == ProductStatus.Published)
            {
                throw new BusinessRuleException(
                    "Published products cannot be deleted.");
            }

            _productRepository.Delete(product);

            await _productRepository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        private static void ValidateProduct(
            CreateProductDto dto)
        {
            var results = new List<ValidationResult>();

            var isValid = Validator.TryValidateObject(
                dto,
                new ValidationContext(dto),
                results,
                validateAllProperties: true);

            if (!isValid)
            {
                throw new BusinessRuleException(
                    string.Join("; ",
                        results.Select(x => x.ErrorMessage)));
            }

            if (decimal.Round(dto.Price, 2) != dto.Price)
            {
                throw new BusinessRuleException(
                    "Price cannot have more than two decimal places.");
            }

            if (dto.Description is null)
            {
                throw new BusinessRuleException(
                    "Description cannot be null.");
            }
        }

        private static void EnsureEditable(Product product)
        {
            if (product.Status is ProductStatus.Pending
                or ProductStatus.Publishing)
            {
                throw new BusinessRuleException(
                    "Products waiting for publication or being published cannot be modified.");
            }
        }

        private async Task ValidateCategoryAsync(
            Guid? categoryId,
            CancellationToken cancellationToken)
        {
            if (!categoryId.HasValue)
                return;

            var exists = await _categoryRepository.ExistsAsync(
                categoryId.Value,
                cancellationToken);

            if (!exists)
            {
                throw new BusinessRuleException(
                    "Selected category does not exist.");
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
