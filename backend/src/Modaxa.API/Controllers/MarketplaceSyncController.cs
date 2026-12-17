using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/sync")]
public sealed class MarketplaceSyncController(IShopierSyncService syncService) : ControllerBase
{
    [HttpPost("categories")]
    public async Task<ActionResult<SyncResultDto>> SyncCategories(Guid workspaceId, Guid storeId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        return Ok(await syncService.SyncCategoriesAsync(workspaceId, userId, storeId, cancellationToken));
    }

    [HttpPost("products")]
    public async Task<ActionResult<SyncResultDto>> SyncProducts(Guid workspaceId, Guid storeId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        return Ok(await syncService.SyncProductsAsync(workspaceId, userId, storeId, cancellationToken));
    }
}
