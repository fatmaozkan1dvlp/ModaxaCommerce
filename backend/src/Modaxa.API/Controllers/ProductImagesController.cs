using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Route("api/products/{productId:guid}/images")]
    public class ProductImagesController : ControllerBase
    {
        private readonly IProductImageService _imageService;

        public ProductImagesController(
            IProductImageService imageService)
        {
            _imageService = imageService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            Guid productId,
            CancellationToken cancellationToken)
        {
            var images = await _imageService
                .GetAllAsync(productId, cancellationToken);

            return images is null
                ? NotFound()
                : Ok(images);
        }

        [HttpPost]
        public async Task<IActionResult> Add(
            Guid productId,
            AddProductImageDto dto,
            CancellationToken cancellationToken)
        {
            var image = await _imageService.AddAsync(
                productId,
                dto,
                cancellationToken);

            return image is null
                ? NotFound()
                : StatusCode(
                    StatusCodes.Status201Created,
                    image);
        }

        [HttpDelete("{imageId:guid}")]
        public async Task<IActionResult> Delete(
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken)
        {
            var deleted = await _imageService.DeleteAsync(
                productId,
                imageId,
                cancellationToken);

            return deleted
                ? NoContent()
                : NotFound();
        }

        [HttpPut("{imageId:guid}/main")]
        public async Task<IActionResult> SetMainImage(
            Guid productId,
            Guid imageId,
            CancellationToken cancellationToken)
        {
            var updated = await _imageService
                .SetMainImageAsync(
                    productId,
                    imageId,
                    cancellationToken);

            return updated
                ? NoContent()
                : NotFound();
        }

        [HttpPut("reorder")]
        public async Task<IActionResult> Reorder(
            Guid productId,
            [FromBody] List<Guid> imageIds,
            CancellationToken cancellationToken)
        {
            var updated = await _imageService.ReorderAsync(
                productId,
                imageIds,
                cancellationToken);

            return updated
                ? NoContent()
                : NotFound();
        }
    }
}
