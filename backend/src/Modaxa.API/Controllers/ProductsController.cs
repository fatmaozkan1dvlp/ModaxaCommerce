using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Services;
using System.Security.Claims;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/products")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IProductPublishService _productPublishService;

        public ProductsController(
            IProductService productService,
            IProductPublishService productPublishService)
        {
            _productService = productService;
            _productPublishService = productPublishService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            Guid workspaceId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var products = await _productService.GetAllAsync(
                workspaceId,
                userId,
                cancellationToken);

            return Ok(products);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(
            Guid workspaceId,
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var product = await _productService.GetByIdAsync(
                workspaceId,
                userId,
                id,
                cancellationToken);

            return product is null
                ? NotFound()
                : Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            Guid workspaceId,
            [FromBody] CreateProductDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var product = await _productService.CreateAsync(
                workspaceId,
                userId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new
                {
                    workspaceId,
                    id = product.Id
                },
                product);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(
            Guid workspaceId,
            Guid id,
            [FromBody] UpdateProductDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var updated = await _productService.UpdateAsync(
                workspaceId,
                userId,
                id,
                request,
                cancellationToken);

            return updated
                ? NoContent()
                : NotFound();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(
            Guid workspaceId,
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var deleted = await _productService.DeleteAsync(
                workspaceId,
                userId,
                id,
                cancellationToken);

            return deleted
                ? NoContent()
                : NotFound();
        }


        [HttpPost("{id:guid}/publish")]
        public async Task<IActionResult> Publish(
            Guid workspaceId,
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var result = await _productPublishService
                .PublishAsync(
                    workspaceId,
                    userId,
                    id,
                    cancellationToken);

            return result is null
                ? NotFound()
                : Ok(result);
        }

        private bool TryGetUserId(out Guid userId)
        {
            return Guid.TryParse(
                User.FindFirstValue("sub"),
                out userId);
        }
    }
}
