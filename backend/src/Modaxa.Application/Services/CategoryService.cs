using Modaxa.Application.DTOs.Categories;
using Modaxa.Application.Interface.Repositories;
using Modaxa.Application.Interfaces.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(
            ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            var categories = await _categoryRepository
                .GetAllAsync(cancellationToken);

            return categories.Select(x => new CategoryDto
            {
                Id = x.Id,
                Name = x.Name,
                ShopierCategoryId = x.ShopierCategoryId,
                Placement = x.Placement
            }).ToList();
        }
    }
}
