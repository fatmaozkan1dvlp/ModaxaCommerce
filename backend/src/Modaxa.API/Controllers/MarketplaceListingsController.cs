using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;

namespace Modaxa.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/listings")]
public sealed class MarketplaceListingsController(
    IWorkspaceAuthorizationService authorization,
    IStoreRepository stores,
    IProductListingRepository listings)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MarketplaceListingDto>>> GetAll(
        Guid workspaceId,
        Guid storeId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewProducts, cancellationToken);

        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewStores, cancellationToken);

        await EnsureStoreAsync(workspaceId, storeId, cancellationToken);

        var result = await listings.GetByStoreIdAsync(
            workspaceId, storeId, cancellationToken);

        return Ok(result.Select(Map).ToArray());
    }

    [HttpGet("{listingId:guid}")]
    public async Task<ActionResult<MarketplaceListingDto>> Get(
        Guid workspaceId,
        Guid storeId,
        Guid listingId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewProducts, cancellationToken);

        await authorization.EnsurePermissionAsync(
            workspaceId, userId, WorkspacePermission.ViewStores, cancellationToken);

        await EnsureStoreAsync(workspaceId, storeId, cancellationToken);

        var listing = await listings.GetByIdAsync(
            workspaceId, listingId, cancellationToken);

        return listing is null || listing.StoreId != storeId
            ? NotFound()
            : Ok(Map(listing));
    }

    private async Task EnsureStoreAsync(
        Guid workspaceId, Guid storeId, CancellationToken cancellationToken)
    {
        var store = await stores.GetByIdAsync(
            workspaceId, storeId, cancellationToken);

        if (store is null)
            throw new KeyNotFoundException("Store not found.");
    }

    private static MarketplaceListingDto Map(ProductListing x) => new(
        x.Id,
        x.WorkspaceId,
        x.ProductId,
        x.StoreId,
        x.ExternalProductId,
        x.ExternalProductUrl,
        x.Status,
        x.LastPublishError,
        x.PublishedAt,
        x.LastSyncedAt);
}
