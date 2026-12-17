using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers;

/// <summary>
/// Durable scheduling only. These endpoints do not call any remote marketplace.
/// A background dispatcher will be introduced only after OAuth, reconciliation
/// and safe recovery tests have been completed.
/// </summary>
[ApiController]
[Authorize]
[Route("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/publish-jobs")]
public sealed class PublishJobsController(IPublishJobService service)
    : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PublishJobDto>> Enqueue(
        Guid workspaceId,
        Guid storeId,
        [FromBody] EnqueuePublishJobRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await service.EnqueueAsync(
            workspaceId, userId, storeId, request, cancellationToken);

        return AcceptedAtAction(
            nameof(GetById),
            new { workspaceId, storeId, jobId = result.Id },
            result);
    }

    [HttpGet("{jobId:guid}")]
    public async Task<ActionResult<PublishJobDto>> GetById(
        Guid workspaceId, Guid storeId, Guid jobId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await service.GetAsync(
            workspaceId, userId, storeId, jobId, cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PublishJobDto>>> GetRecent(
        Guid workspaceId, Guid storeId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        return Ok(await service.GetRecentAsync(
            workspaceId, userId, storeId, cancellationToken));
    }

    [HttpPost("{jobId:guid}/cancel")]
    public async Task<ActionResult<PublishJobDto>> Cancel(
        Guid workspaceId, Guid storeId, Guid jobId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var result = await service.CancelQueuedAsync(
            workspaceId, userId, storeId, jobId, cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub"), out userId);
}
