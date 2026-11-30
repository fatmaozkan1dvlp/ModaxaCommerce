using Modaxa.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interface.Services
{
    public interface IProductService
    {
        Task<IReadOnlyList<ProductDto>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<ProductDto?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<ProductDto> CreateAsync(
            CreateProductDto dto,
            CancellationToken cancellationToken = default);

        Task<bool> UpdateAsync(
            Guid id,
            UpdateProductDto dto,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}
