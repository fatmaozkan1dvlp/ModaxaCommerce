using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Auth;
using Modaxa.Application.Interfaces.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [AllowAnonymous]
        [EnableRateLimiting("register")]
        [HttpPost("register")]
        [ProducesResponseType(typeof(RegisterResultDto), 201)]
        [ProducesResponseType(typeof(RegisterResultDto), 400)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> Register(
            [FromBody] RegisterRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.RegisterAsync(
                request,
                cancellationToken);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return StatusCode(
                StatusCodes.Status201Created,
                result);
        }

        [AllowAnonymous]
        [EnableRateLimiting("confirm-email")]
        [HttpPost("confirm-email")]
        [ProducesResponseType(typeof(AuthOperationResultDto), 200)]
        [ProducesResponseType(typeof(AuthOperationResultDto), 400)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> ConfirmEmail(
            [FromBody] ConfirmEmailRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.ConfirmEmailAsync(
                request,
                cancellationToken);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [AllowAnonymous]
        [EnableRateLimiting("resend-confirmation")]
        [HttpPost("resend-confirmation")]
        [ProducesResponseType(typeof(AuthOperationResultDto), 200)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> ResendConfirmation(
            [FromBody] ResendConfirmationRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.ResendConfirmationAsync(
                request,
                cancellationToken);

            return Ok(result);
        }


        [AllowAnonymous]
        [EnableRateLimiting("login")]
        [HttpPost("login")]
        [ProducesResponseType(typeof(LoginResultDto), 200)]
        [ProducesResponseType(typeof(LoginResultDto), 401)]
        [ProducesResponseType(400)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> Login(
            [FromBody] LoginRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.LoginAsync(
                request,
                cancellationToken);

            if (!result.Success)
            {
                return Unauthorized(result);
            }

            return Ok(result);
        }


        [AllowAnonymous]
        [EnableRateLimiting("refresh")]
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(LoginResultDto), 200)]
        [ProducesResponseType(typeof(LoginResultDto), 401)]
        [ProducesResponseType(400)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> Refresh(
            [FromBody] RefreshTokenRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.RefreshAsync(
                request,
                cancellationToken);

            if (!result.Success)
            {
                return Unauthorized(result);
            }

            return Ok(result);
        }


        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(typeof(UserDto), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Me(
            CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirstValue("sub");

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized();
            }

            var user = await _authService.GetCurrentUserAsync(
                userId,
                cancellationToken);

            if (user is null)
            {
                return Unauthorized();
            }

            return Ok(user);
        }



        [AllowAnonymous]
        [EnableRateLimiting("logout")]
        [HttpPost("logout")]
        [ProducesResponseType(204)]
        [ProducesResponseType(400)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> Logout(
            [FromBody] LogoutRequestDto request,
            CancellationToken cancellationToken)
        {
            await _authService.LogoutAsync(
                request,
                cancellationToken);

            return NoContent();
        }

    }
}
