using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Policies;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Authorization
{
    public class WorkspaceAuthorizationService
    : IWorkspaceAuthorizationService
    {
        private readonly AppDbContext _context;

        public WorkspaceAuthorizationService(
            AppDbContext context)
        {
            _context = context;
        }

        public async Task<WorkspaceRole?> GetRoleAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            if (workspaceId == Guid.Empty ||
                userId == Guid.Empty)
            {
                return null;
            }

            return await _context.WorkspaceMembers
                .AsNoTracking()
                .Where(x =>
                    x.WorkspaceId == workspaceId &&
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Workspace.IsActive)
                .Select(x => (WorkspaceRole?)x.Role)
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> IsMemberAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var role = await GetRoleAsync(
                workspaceId,
                userId,
                cancellationToken);

            return role.HasValue &&
                Enum.IsDefined(role.Value);
        }

        public async Task<bool> HasPermissionAsync(
            Guid workspaceId,
            Guid userId,
            WorkspacePermission permission,
            CancellationToken cancellationToken = default)
        {
            var role = await GetRoleAsync(
                workspaceId,
                userId,
                cancellationToken);

            return role.HasValue &&
                WorkspacePermissionPolicy.HasPermission(
                    role.Value,
                    permission);
        }

        public async Task EnsurePermissionAsync(
            Guid workspaceId,
            Guid userId,
            WorkspacePermission permission,
            CancellationToken cancellationToken = default)
        {
            var role = await GetRoleAsync(
                workspaceId,
                userId,
                cancellationToken);

            if (!role.HasValue)
            {
                throw new KeyNotFoundException(
                    "Workspace not found.");
            }

            if (!WorkspacePermissionPolicy.HasPermission(
                role.Value,
                permission))
            {
                throw new UnauthorizedAccessException(
                    "Insufficient workspace permissions.");
            }
        }
    }
}
