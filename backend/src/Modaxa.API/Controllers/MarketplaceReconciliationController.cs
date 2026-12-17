using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/listings")]
public sealed class MarketplaceReconciliationController(
    IMarketplaceReconciliationService reconciliation)
    : ControllerBase
{
    [HttpPost("{listingId:guid}/reconcile")]
    public async Task<ActionResult<ProductPublishResultDto>> Reconcile(
        Guid workspaceId,
        Guid storeId,
        Guid listingId,
        [FromBody] ReconcileListingRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var result = await reconciliation.ReconcileAsync(
            workspaceId,
            userId,
            storeId,
            listingId,
            request.RemoteProductId,
            cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }
}
