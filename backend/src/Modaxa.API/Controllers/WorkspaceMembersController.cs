using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Workspaces;
using Modaxa.Application.Interfaces.Services;

namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/members")]
    public class WorkspaceMembersController : ControllerBase
    {
        private readonly IWorkspaceMemberService _service;

        public WorkspaceMembersController(
            IWorkspaceMemberService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetMembers(
            Guid workspaceId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var members = await _service.GetMembersAsync(
                workspaceId, userId, cancellationToken);

            return members is null
                ? NotFound()
                : Ok(members);
        }

        [HttpPost]
        public async Task<IActionResult> AddMember(
            Guid workspaceId,
            [FromBody] AddWorkspaceMemberDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            try
            {
                var member = await _service.AddMemberAsync(
                    workspaceId,
                    userId,
                    request,
                    cancellationToken);

                return member is null
                    ? NotFound()
                    : StatusCode(201, member);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpPut("{memberId:guid}/role")]
        public async Task<IActionResult> UpdateRole(
            Guid workspaceId,
            Guid memberId,
            [FromBody] UpdateWorkspaceMemberRoleDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            try
            {
                var member = await _service.UpdateRoleAsync(
                    workspaceId,
                    userId,
                    memberId,
                    request,
                    cancellationToken);

                return member is null
                    ? NotFound()
                    : Ok(member);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpDelete("{memberId:guid}")]
        public async Task<IActionResult> RemoveMember(
            Guid workspaceId,
            Guid memberId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            try
            {
                var removed = await _service.RemoveMemberAsync(
                    workspaceId,
                    userId,
                    memberId,
                    cancellationToken);

                return removed
                    ? NoContent()
                    : NotFound();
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
