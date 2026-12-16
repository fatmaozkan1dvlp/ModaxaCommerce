using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Authorization
{
    public interface IWorkspaceAuthorizationService
    {
        Task<WorkspaceRole?> GetRoleAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<bool> IsMemberAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<bool> HasPermissionAsync(
            Guid workspaceId,
            Guid userId,
            WorkspacePermission permission,
            CancellationToken cancellationToken = default);

        Task EnsurePermissionAsync(
            Guid workspaceId,
            Guid userId,
            WorkspacePermission permission,
            CancellationToken cancellationToken = default);
    }
}
