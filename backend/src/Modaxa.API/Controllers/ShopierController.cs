using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/shopier")]
    public class ShopierController : ControllerBase
    {
        private readonly IShopierClient _shopierClient;
        private readonly IShopierSyncService _shopierSyncService;
        private readonly ILegacyShopierAccessService _shopierAccess;

        public ShopierController(
            IShopierClient shopierClient,
            IShopierSyncService shopierSyncService,
            ILegacyShopierAccessService shopierAccess)
        {
            _shopierClient = shopierClient;
            _shopierSyncService = shopierSyncService;
            _shopierAccess = shopierAccess;
        }

        [HttpGet("products")]
        public async Task<ActionResult<IReadOnlyList<ShopierProductDto>>>
            GetProducts(
                Guid workspaceId,
                CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var products = await _shopierClient
                .GetProductsAsync(cancellationToken);

            return Ok(products);
        }

        [HttpGet("categories")]
        public async Task<ActionResult<IReadOnlyList<ShopierCategoryDto>>>
            GetCategories(
                Guid workspaceId,
                CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var categories = await _shopierClient
                .GetCategoriesAsync(cancellationToken);

            return Ok(categories);
        }

        [HttpGet("orders")]
        public async Task<IActionResult> GetOrders(
            Guid workspaceId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var orders = await _shopierClient
                .GetOrdersAsync(cancellationToken);

            return Ok(orders);
        }

        [HttpGet("owner")]
        public async Task<IActionResult> GetOwner(
            Guid workspaceId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            await _shopierAccess.EnsureAccessAsync(
                workspaceId,
                userId,
                cancellationToken);

            var owner = await _shopierClient
                .GetShopOwnerAsync(cancellationToken);

            return Ok(owner);
        }

        [HttpPost("sync/categories")]
        public async Task<ActionResult<SyncResultDto>>
            SyncCategories(
                Guid workspaceId,
                CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var result = await _shopierSyncService
                .SyncCategoriesAsync(
                    workspaceId,
                    userId,
                    cancellationToken);

            return Ok(result);
        }

        [HttpPost("sync/products")]
        public async Task<ActionResult<SyncResultDto>>
            SyncProducts(
                Guid workspaceId,
                CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var result = await _shopierSyncService
                .SyncProductsAsync(
                    workspaceId,
                    userId,
                    cancellationToken);

            return Ok(result);
        }

        private bool TryGetUserId(out Guid userId)
        {
            return Guid.TryParse(
                User.FindFirstValue("sub"),
                out userId);
        }
    }
}
