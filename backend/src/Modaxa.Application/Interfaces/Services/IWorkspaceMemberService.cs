using Modaxa.Application.DTOs.Workspaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IWorkspaceMemberService
    {
        Task<IReadOnlyList<WorkspaceMemberDto>?> GetMembersAsync(
            Guid workspaceId,
            Guid currentUserId,
            CancellationToken cancellationToken = default);

        Task<WorkspaceMemberDto?> AddMemberAsync(
            Guid workspaceId,
            Guid currentUserId,
            AddWorkspaceMemberDto request,
            CancellationToken cancellationToken = default);

        Task<WorkspaceMemberDto?> UpdateRoleAsync(
            Guid workspaceId,
            Guid currentUserId,
            Guid memberId,
            UpdateWorkspaceMemberRoleDto request,
            CancellationToken cancellationToken = default);

        Task<bool> RemoveMemberAsync(
            Guid workspaceId,
            Guid currentUserId,
            Guid memberId,
            CancellationToken cancellationToken = default);
    }
}
