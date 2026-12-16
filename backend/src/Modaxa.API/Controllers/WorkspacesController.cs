using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Workspaces;
using Modaxa.Application.Interfaces.Services;
using System.Security.Claims;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces")]
    public class WorkspacesController : ControllerBase
    {
        private readonly IWorkspaceService _workspaceService;

        public WorkspacesController(
            IWorkspaceService workspaceService)
        {
            _workspaceService = workspaceService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            var workspaces = await _workspaceService
                .GetAllAsync(userId, cancellationToken);

            return Ok(workspaces);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            var workspace = await _workspaceService
                .GetByIdAsync(
                    id,
                    userId,
                    cancellationToken);

            return workspace is null
                ? NotFound()
                : Ok(workspace);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CreateWorkspaceDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            var workspace = await _workspaceService
                .CreateAsync(
                    userId,
                    request,
                    cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = workspace.Id },
                workspace);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(
            Guid id,
            [FromBody] UpdateWorkspaceDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
            {
                return Unauthorized();
            }

            try
            {
                var workspace = await _workspaceService
                    .UpdateAsync(
                        id,
                        userId,
                        request,
                        cancellationToken);

                return workspace is null
                    ? NotFound()
                    : Ok(workspace);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        private bool TryGetUserId(out Guid userId)
        {
            return Guid.TryParse(
                User.FindFirstValue("sub"),
                out userId);
        }
    }
}
