using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Modaxa.Application.DTOs.Workspaces;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Identity;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Services
{
    public class WorkspaceMemberService : IWorkspaceMemberService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public WorkspaceMemberService(
            AppDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IReadOnlyList<WorkspaceMemberDto>?>
            GetMembersAsync(
                Guid workspaceId,
                Guid currentUserId,
                CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(
                workspaceId, currentUserId, cancellationToken);

            if (actor is null)
                return null;

            return await (
                from member in _context.WorkspaceMembers.AsNoTracking()
                join user in _context.Users.AsNoTracking()
                    on member.UserId equals user.Id
                where member.WorkspaceId == workspaceId
                    && member.IsActive
                orderby member.Role, member.CreatedAt
                select new WorkspaceMemberDto
                {
                    Id = member.Id,
                    UserId = member.UserId,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email ?? string.Empty,
                    Role = member.Role,
                    IsActive = member.IsActive,
                    CreatedAt = member.CreatedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<WorkspaceMemberDto?> AddMemberAsync(
            Guid workspaceId,
            Guid currentUserId,
            AddWorkspaceMemberDto request,
            CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(
                workspaceId, currentUserId, cancellationToken);

            if (actor is null)
                return null;

            EnsureCanManageMembers(actor.Role);
            EnsureAssignableRole(actor.Role, request.Role);

            var user = await _userManager.FindByEmailAsync(
                request.Email.Trim());

            if (user is null || !user.EmailConfirmed)
            {
                throw new BusinessRuleException(
                    "An eligible user could not be found.");
            }

            var existingMember = await _context.WorkspaceMembers
                .SingleOrDefaultAsync(x =>
                    x.WorkspaceId == workspaceId &&
                    x.UserId == user.Id,
                    cancellationToken);

            if (existingMember is not null)
            {
                if (existingMember.IsActive)
                {
                    throw new BusinessRuleException(
                        "User is already a workspace member.");
                }

                EnsureCanManageTarget(
                    actor.Role, existingMember.Role);

                existingMember.IsActive = true;
                existingMember.Role = request.Role;
                existingMember.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                return MapToDto(existingMember, user);
            }

            var member = new WorkspaceMember
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspaceId,
                UserId = user.Id,
                Role = request.Role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _context.WorkspaceMembers.AddAsync(
                member, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return MapToDto(member, user);
        }

        public async Task<WorkspaceMemberDto?> UpdateRoleAsync(
            Guid workspaceId,
            Guid currentUserId,
            Guid memberId,
            UpdateWorkspaceMemberRoleDto request,
            CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(
                workspaceId, currentUserId, cancellationToken);

            if (actor is null)
                return null;

            EnsureCanManageMembers(actor.Role);
            EnsureAssignableRole(actor.Role, request.Role);

            var member = await _context.WorkspaceMembers
                .SingleOrDefaultAsync(x =>
                    x.Id == memberId &&
                    x.WorkspaceId == workspaceId &&
                    x.IsActive,
                    cancellationToken);

            if (member is null)
                return null;

            EnsureCanManageTarget(actor.Role, member.Role);

            var user = await _userManager.FindByIdAsync(
                member.UserId.ToString());

            if (user is null)
                return null;

            member.Role = request.Role;
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return MapToDto(member, user);
        }

        public async Task<bool> RemoveMemberAsync(
            Guid workspaceId,
            Guid currentUserId,
            Guid memberId,
            CancellationToken cancellationToken = default)
        {
            var actor = await GetActorAsync(
                workspaceId, currentUserId, cancellationToken);

            if (actor is null)
                return false;

            EnsureCanManageMembers(actor.Role);

            var member = await _context.WorkspaceMembers
                .SingleOrDefaultAsync(x =>
                    x.Id == memberId &&
                    x.WorkspaceId == workspaceId &&
                    x.IsActive,
                    cancellationToken);

            if (member is null)
                return false;

            EnsureCanManageTarget(actor.Role, member.Role);

            member.IsActive = false;
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        private Task<WorkspaceMember?> GetActorAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken)
        {
            return _context.WorkspaceMembers
                .AsNoTracking()
                .SingleOrDefaultAsync(x =>
                    x.WorkspaceId == workspaceId &&
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Workspace.IsActive,
                    cancellationToken);
        }

        private static void EnsureCanManageMembers(
            WorkspaceRole actorRole)
        {
            if (actorRole != WorkspaceRole.Owner &&
                actorRole != WorkspaceRole.Admin)
            {
                throw new UnauthorizedAccessException(
                    "Insufficient workspace permissions.");
            }
        }

        private static void EnsureAssignableRole(
            WorkspaceRole actorRole,
            WorkspaceRole targetRole)
        {
            if (!Enum.IsDefined(targetRole))
            {
                throw new BusinessRuleException(
                    "Invalid workspace role.");
            }

            if (targetRole == WorkspaceRole.Owner)
            {
                throw new BusinessRuleException(
                    "Owner role cannot be assigned.");
            }

            if (actorRole == WorkspaceRole.Admin &&
                targetRole == WorkspaceRole.Admin)
            {
                throw new UnauthorizedAccessException(
                    "Admins cannot assign the Admin role.");
            }
        }

        private static void EnsureCanManageTarget(
            WorkspaceRole actorRole,
            WorkspaceRole targetRole)
        {
            if (targetRole == WorkspaceRole.Owner)
            {
                throw new UnauthorizedAccessException(
                    "Workspace owner cannot be modified.");
            }

            if (actorRole == WorkspaceRole.Admin &&
                targetRole == WorkspaceRole.Admin)
            {
                throw new UnauthorizedAccessException(
                    "Admins cannot modify other admins.");
            }
        }

        private static WorkspaceMemberDto MapToDto(
            WorkspaceMember member,
            ApplicationUser user)
        {
            return new WorkspaceMemberDto
            {
                Id = member.Id,
                UserId = member.UserId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                Role = member.Role,
                IsActive = member.IsActive,
                CreatedAt = member.CreatedAt
            };
        }
    }
}
