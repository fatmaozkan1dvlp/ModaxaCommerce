using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ShopierController : ControllerBase
    {
        private readonly IShopierClient _shopierClient;
        private readonly IShopierSyncService _shopierSyncService;

        public ShopierController(
            IShopierClient shopierClient,
            IShopierSyncService shopierSyncService)
        {
            _shopierClient = shopierClient;
            _shopierSyncService = shopierSyncService;
        }

        [HttpGet("products")]
        public async Task<ActionResult<IReadOnlyList<ShopierProductDto>>>
            GetProducts(CancellationToken cancellationToken)
        {
            var products = await _shopierClient
                .GetProductsAsync(cancellationToken);

            return Ok(products);
        }

        [HttpGet("categories")]
        public async Task<ActionResult<IReadOnlyList<ShopierCategoryDto>>>
            GetCategories(CancellationToken cancellationToken)
        {
            var categories = await _shopierClient
                .GetCategoriesAsync(cancellationToken);

            return Ok(categories);
        }

        [HttpGet("orders")]
        public async Task<IActionResult> GetOrders(
            CancellationToken cancellationToken)
        {
            var orders = await _shopierClient
                .GetOrdersAsync(cancellationToken);

            return Ok(orders);
        }

        [HttpGet("owner")]
        public async Task<IActionResult> GetOwner(
            CancellationToken cancellationToken)
        {
            var owner = await _shopierClient
                .GetShopOwnerAsync(cancellationToken);

            return Ok(owner);
        }

        [HttpPost("sync/categories")]
        public async Task<ActionResult<SyncResultDto>>
            SyncCategories(CancellationToken cancellationToken)
        {
            var result = await _shopierSyncService
                .SyncCategoriesAsync(cancellationToken);

            return Ok(result);
        }

        [HttpPost("sync/products")]
        public async Task<ActionResult<SyncResultDto>>
            SyncProducts(CancellationToken cancellationToken)
        {
            var result = await _shopierSyncService
                .SyncProductsAsync(cancellationToken);

            return Ok(result);
        }
    }
}
