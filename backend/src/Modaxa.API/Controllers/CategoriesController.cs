using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Categories;
using Modaxa.Application.Interfaces.Services;
using System.Security.Claims;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/categories")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(
            ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            Guid workspaceId,
            CancellationToken cancellationToken)
        {
            if (!Guid.TryParse(
                User.FindFirstValue("sub"),
                out var userId))
            {
                return Unauthorized();
            }

            var categories = await _categoryService.GetAllAsync(
                workspaceId,
                userId,
                cancellationToken);

            return Ok(categories);
        }
    }
}
