using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Categories;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(
            ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<CategoryDto>>>
            GetAll(CancellationToken cancellationToken)
        {
            var categories = await _categoryService
                .GetAllAsync(cancellationToken);

            return Ok(categories);
        }
    }
}
