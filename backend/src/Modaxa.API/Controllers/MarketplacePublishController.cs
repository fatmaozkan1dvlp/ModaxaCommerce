using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Services;
using System.Security.Claims;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/publish")]
    public sealed class MarketplacePublishController : ControllerBase
    {
        private readonly IProductPublishService _publishService;

        public MarketplacePublishController(
            IProductPublishService publishService)
        {
            _publishService = publishService;
        }

        [HttpPost("products/{productId:guid}")]
        public async Task<ActionResult<ProductPublishResultDto>>
            PublishProduct(
                Guid workspaceId,
                Guid storeId,
                Guid productId,
                CancellationToken cancellationToken)
        {
            if (!Guid.TryParse(
                User.FindFirstValue("sub"),
                out var userId))
            {
                return Unauthorized();
            }

            var result = await _publishService.PublishAsync(
                workspaceId,
                userId,
                storeId,
                productId,
                cancellationToken);

            if (result is null)
                return NotFound();

            return Ok(result);
        }
    }
}
