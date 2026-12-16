using Modaxa.Application.DTOs.Categories;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly IWorkspaceAuthorizationService _authorization;

        public CategoryService(
            ICategoryRepository categoryRepository,
            IWorkspaceAuthorizationService authorization)
        {
            _categoryRepository = categoryRepository;
            _authorization = authorization;
        }

        public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ViewCategories,
                cancellationToken);

            var categories = await _categoryRepository.GetAllAsync(
                workspaceId,
                cancellationToken);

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
