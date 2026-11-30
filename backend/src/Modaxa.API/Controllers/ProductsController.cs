using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interface.Services;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IProductPublishService _publishService;

        public ProductsController(
            IProductService productService,
            IProductPublishService publishService)
        {
            _productService = productService;
            _publishService = publishService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            CancellationToken cancellationToken)
        {
            var products = await _productService
                .GetAllAsync(cancellationToken);

            return Ok(products);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(
            Guid id,
            CancellationToken cancellationToken)
        {
            var product = await _productService
                .GetByIdAsync(id, cancellationToken);

            return product is null
                ? NotFound()
                : Ok(product);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            CreateProductDto dto,
            CancellationToken cancellationToken)
        {
            var product = await _productService
                .CreateAsync(dto, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = product.Id },
                product);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(
            Guid id,
            UpdateProductDto dto,
            CancellationToken cancellationToken)
        {
            var updated = await _productService
                .UpdateAsync(id, dto, cancellationToken);

            return updated
                ? NoContent()
                : NotFound();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(
            Guid id,
            CancellationToken cancellationToken)
        {
            var deleted = await _productService
                .DeleteAsync(id, cancellationToken);

            return deleted
                ? NoContent()
                : NotFound();
        }

        [HttpPost("{id:guid}/publish")]
        public async Task<IActionResult> Publish(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await _publishService
                .PublishAsync(id, cancellationToken);

            if (result is null)
            {
                return NotFound();
            }

            if (result.RequiresReview)
            {
                return Conflict(result);
            }

            return Ok(result);
        }
    }
}
