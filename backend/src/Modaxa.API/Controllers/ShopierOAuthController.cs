using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Enums;

namespace Modaxa.API.Controllers;

/// <summary>
/// Stable public OAuth callback path, independent from the eventual SPA domain.
/// The Shopier-specific gateway remains unconfigured until a real app and its
/// documented exchange/owner endpoints are available.
/// </summary>
[ApiController]
public sealed class ShopierOAuthController(IStoreOAuthFlowService oauth)
    : ControllerBase
{
    public const string CallbackPath = "/api/integrations/shopier/oauth/callback";

    [Authorize]
    [HttpPost("api/workspaces/{workspaceId:guid}/stores/{storeId:guid}/oauth/shopier/begin")]
    [EnableRateLimiting("shopier-oauth-begin")]
    public async Task<IActionResult> Begin(
        Guid workspaceId,
        Guid storeId,
        CancellationToken cancellationToken)
    {
        ApplySensitiveResponseHeaders();

        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        // BeginAsync enforces ManageStores + store/workspace association.
        // If the developer application is unconfigured it fails closed,
        // without creating an OAuth state or requesting a remote token.
        var uri = await oauth.BeginAsync(
            workspaceId,
            userId,
            storeId,
            MarketplaceProvider.Shopier,
            cancellationToken);

        return Ok(new { authorizationUrl = uri.AbsoluteUri });
    }

    /// <summary>
    /// Must be reachable via the single HTTPS Redirect URI registered with
    /// Shopier. Never embed tenant/store IDs or tokens in this callback URL.
    /// State identifies the original initiating user and store on the server.
    /// </summary>
    [AllowAnonymous]
    [HttpGet(CallbackPath)]
    [EnableRateLimiting("shopier-oauth-callback")]
    public async Task<IActionResult> Callback(
        [FromQuery] string? state,
        [FromQuery] string? code,
        [FromQuery] string? error,
        CancellationToken cancellationToken)
    {
        ApplySensitiveResponseHeaders();

        if (string.IsNullOrWhiteSpace(state))
            return BadRequest(new
            {
                error = "invalid_oauth_state",
                message = "Missing authorization state."
            });

        // State is a single-use random bearer value. This entrypoint is
        // anonymous by design: Shopier cannot send the Modaxa JWT.
        // CompleteAsync consumes state and verifies seller identity before
        // credentials are encrypted and stored.
        var result = await oauth.CompleteAsync(
            MarketplaceProvider.Shopier,
            state,
            code,
            error,
            cancellationToken);

        // Never return the authorization code, state, tokens or seller details.
        return Ok(new
        {
            connected = result.Connected,
            workspaceId = result.WorkspaceId,
            storeId = result.StoreId
        });
    }

    private void ApplySensitiveResponseHeaders()
    {
        Response.Headers.CacheControl = "no-store, max-age=0";
        Response.Headers["Pragma"] = "no-cache";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
    }
}
