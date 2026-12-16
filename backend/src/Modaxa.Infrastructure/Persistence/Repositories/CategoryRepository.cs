using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Repositories
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly AppDbContext _context;

        public CategoryRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task<bool> ExistsAsync(
            Guid workspaceId,
            Guid categoryId,
            CancellationToken cancellationToken = default)
        {
            return _context.Categories.AnyAsync(x =>
                x.Id == categoryId &&
                x.WorkspaceId == workspaceId,
                cancellationToken);
        }

        public async Task<IReadOnlyList<Category>> GetAllAsync(
            Guid workspaceId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .AsNoTracking()
                .Where(x => x.WorkspaceId == workspaceId)
                .OrderBy(x => x.Placement)
                .ThenBy(x => x.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Category>>
            GetShopierCategoriesAsync(
                Guid workspaceId,
                CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .Where(x =>
                    x.WorkspaceId == workspaceId &&
                    x.ShopierCategoryId != null)
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(
            Guid workspaceId,
            Category category,
            CancellationToken cancellationToken = default)
        {
            if (workspaceId == Guid.Empty)
            {
                throw new BusinessRuleException(
                    "Workspace ID is required.");
            }

            if (category.WorkspaceId != Guid.Empty &&
                category.WorkspaceId != workspaceId)
            {
                throw new BusinessRuleException(
                    "Invalid category workspace.");
            }

            category.WorkspaceId = workspaceId;

            await _context.Categories.AddAsync(
                category,
                cancellationToken);
        }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return _context.SaveChangesAsync(
                cancellationToken);
        }
    }
}
