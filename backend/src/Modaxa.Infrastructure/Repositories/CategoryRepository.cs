using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interface.Repositories;
using Modaxa.Domain.Entities;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Repositories
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly AppDbContext _context;

        public CategoryRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<bool> ExistsAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .AnyAsync(x => x.Id == id, cancellationToken);
        }

        public async Task<IReadOnlyList<Category>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .AsNoTracking()
                .OrderBy(x => x.Placement)
                .ThenBy(x => x.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Category>>
            GetShopierCategoriesAsync(
                CancellationToken cancellationToken = default)
        {
            return await _context.Categories
                .Where(x => x.ShopierCategoryId != null)
                .ToListAsync(cancellationToken);
        }

        public async Task AddAsync(
            Category category,
            CancellationToken cancellationToken = default)
        {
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
