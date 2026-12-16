using Modaxa.Application.DTOs.Workspaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Services
{
    public interface IWorkspaceService
    {
        Task<IReadOnlyList<WorkspaceDto>> GetAllAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<WorkspaceDto?> GetByIdAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<WorkspaceDto> CreateAsync(
            Guid userId,
            CreateWorkspaceDto request,
            CancellationToken cancellationToken = default);

        Task<WorkspaceDto?> UpdateAsync(
            Guid workspaceId,
            Guid userId,
            UpdateWorkspaceDto request,
            CancellationToken cancellationToken = default);
    }
}
