using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Repositories
{
    public interface ICategoryRepository
    {
        Task<bool> ExistsAsync(
        Guid workspaceId,
        Guid categoryId,
        CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Category>> GetAllAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Category>> GetShopierCategoriesAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Guid workspaceId,
            Category category,
            CancellationToken cancellationToken = default);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
