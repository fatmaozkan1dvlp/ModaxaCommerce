using Modaxa.Application.DTOs.Categories;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface ICategoryService
    {
        Task<IReadOnlyList<CategoryDto>> GetAllAsync(
            CancellationToken cancellationToken = default);
    }
}
