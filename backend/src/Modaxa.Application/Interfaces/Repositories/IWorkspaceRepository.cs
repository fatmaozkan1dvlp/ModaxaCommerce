using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Repositories
{
    public interface IWorkspaceRepository
    {
        Task<IReadOnlyList<WorkspaceMember>> GetUserWorkspacesAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<WorkspaceMember?> GetMembershipAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<bool> SlugExistsAsync(
            string slug,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            Workspace workspace,
            CancellationToken cancellationToken = default);

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
