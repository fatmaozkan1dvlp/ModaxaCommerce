using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/connection")]
public sealed class StoreConnectionsController(IStoreDisconnectService disconnect)
    : ControllerBase
{
    [HttpDelete]
    public async Task<IActionResult> Disconnect(
        Guid workspaceId,
        Guid storeId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var found = await disconnect.DisconnectAsync(
            workspaceId, userId, storeId, cancellationToken);

        return found ? NoContent() : NotFound();
    }
}
