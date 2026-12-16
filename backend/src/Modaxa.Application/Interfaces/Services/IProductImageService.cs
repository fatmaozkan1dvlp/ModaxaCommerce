using Modaxa.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IProductImageService
    {
        Task<IReadOnlyList<ProductImageDto>> GetAllAsync(
        Guid workspaceId,
        Guid userId,
        Guid productId,
        CancellationToken cancellationToken = default);

        Task<ProductImageDto> AddAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            string remoteUrl,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default);

        Task<bool> SetMainImageAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken = default);

        Task<bool> ReorderAsync(
            Guid workspaceId,
            Guid userId,
            Guid productId,
            IReadOnlyList<Guid> imageIds,
            CancellationToken cancellationToken = default);
    }
}
