using Microsoft.EntityFrameworkCore;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Repositories
{
    public class WorkspaceRepository : IWorkspaceRepository
    {
        private readonly AppDbContext _context;

        public WorkspaceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<WorkspaceMember>>
            GetUserWorkspacesAsync(
                Guid userId,
                CancellationToken cancellationToken = default)
        {
            return await _context.WorkspaceMembers
                .AsNoTracking()
                .Include(x => x.Workspace)
                .Where(x =>
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Workspace.IsActive)
                .OrderBy(x => x.Workspace.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<WorkspaceMember?> GetMembershipAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.WorkspaceMembers
                .Include(x => x.Workspace)
                .SingleOrDefaultAsync(x =>
                    x.WorkspaceId == workspaceId &&
                    x.UserId == userId &&
                    x.IsActive &&
                    x.Workspace.IsActive,
                    cancellationToken);
        }

        public async Task<bool> SlugExistsAsync(
            string slug,
            CancellationToken cancellationToken = default)
        {
            return await _context.Workspaces
                .AnyAsync(x => x.Slug == slug,
                    cancellationToken);
        }

        public async Task AddAsync(
            Workspace workspace,
            CancellationToken cancellationToken = default)
        {
            await _context.Workspaces.AddAsync(
                workspace,
                cancellationToken);
        }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return _context.SaveChangesAsync(cancellationToken);
        }
    }
}
