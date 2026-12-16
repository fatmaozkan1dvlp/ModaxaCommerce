using Modaxa.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IProductService
    {
        Task<IReadOnlyList<ProductDto>> GetAllAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<ProductDto?> GetByIdAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken = default);

        Task<ProductDto> CreateAsync(
            Guid workspaceId,
            Guid userId,
            CreateProductDto request,
            CancellationToken cancellationToken = default);

        Task<bool> UpdateAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            UpdateProductDto request,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            CancellationToken cancellationToken = default);
    }
}
