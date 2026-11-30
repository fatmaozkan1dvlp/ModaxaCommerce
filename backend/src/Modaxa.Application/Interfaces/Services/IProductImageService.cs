using Modaxa.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IProductImageService
    {
        Task<IReadOnlyList<ProductImageDto>?> GetAllAsync(
            Guid productId,
            CancellationToken cancellationToken = default);

        Task<ProductImageDto?> AddAsync(
            Guid productId,
            AddProductImageDto dto,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default);

        Task<bool> SetMainImageAsync(
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default);

        Task<bool> ReorderAsync(
            Guid productId,
            IReadOnlyList<Guid> imageIds,
            CancellationToken cancellationToken = default);
    }
}
