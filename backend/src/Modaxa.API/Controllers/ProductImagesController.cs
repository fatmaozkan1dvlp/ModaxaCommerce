using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/products/{productId:guid}/images")]
    public class ProductImagesController : ControllerBase
    {
        private readonly IProductImageService _service;

        public ProductImagesController(
            IProductImageService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            Guid workspaceId,
            Guid productId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var images = await _service.GetAllAsync(
                workspaceId,
                userId,
                productId,
                cancellationToken);

            return Ok(images);
        }

        [HttpPost]
        public async Task<IActionResult> Add(
            Guid workspaceId,
            Guid productId,
            [FromBody] AddImageRequest request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var image = await _service.AddAsync(
                workspaceId,
                userId,
                productId,
                request.RemoteUrl,
                cancellationToken);

            return StatusCode(201, image);
        }

        [HttpDelete("{imageId:guid}")]
        public async Task<IActionResult> Delete(
            Guid workspaceId,
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var deleted = await _service.DeleteAsync(
                workspaceId,
                userId,
                productId,
                imageId,
                cancellationToken);

            return deleted
                ? NoContent()
                : NotFound();
        }

        [HttpPut("{imageId:guid}/main")]
        public async Task<IActionResult> SetMainImage(
            Guid workspaceId,
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var updated = await _service.SetMainImageAsync(
                workspaceId,
                userId,
                productId,
                imageId,
                cancellationToken);

            return updated
                ? NoContent()
                : NotFound();
        }

        [HttpPut("reorder")]
        public async Task<IActionResult> Reorder(
            Guid workspaceId,
            Guid productId,
            [FromBody] List<Guid> imageIds,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var updated = await _service.ReorderAsync(
                workspaceId,
                userId,
                productId,
                imageIds,
                cancellationToken);

            return updated
                ? NoContent()
                : NotFound();
        }

        private bool TryGetUserId(out Guid userId)
        {
            return Guid.TryParse(
                User.FindFirstValue("sub"),
                out userId);
        }

        public class AddImageRequest
        {
            [Required]
            [StringLength(2048)]
            public string RemoteUrl { get; set; } = string.Empty;
        }
    }
}
