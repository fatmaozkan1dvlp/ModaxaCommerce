using Modaxa.Application.DTOs.Workspaces;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.Services
{
    public class WorkspaceService : IWorkspaceService
    {
        private readonly IWorkspaceRepository _repository;

        public WorkspaceService(
            IWorkspaceRepository repository)
        {
            _repository = repository;
        }

        public async Task<IReadOnlyList<WorkspaceDto>> GetAllAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var memberships = await _repository
                .GetUserWorkspacesAsync(
                    userId,
                    cancellationToken);

            return memberships
                .Select(x => MapToDto(x.Workspace, x.Role))
                .ToList();
        }

        public async Task<WorkspaceDto?> GetByIdAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            var membership = await _repository
                .GetMembershipAsync(
                    workspaceId,
                    userId,
                    cancellationToken);

            if (membership is null)
            {
                return null;
            }

            return MapToDto(
                membership.Workspace,
                membership.Role);
        }

        public async Task<WorkspaceDto> CreateAsync(
            Guid userId,
            CreateWorkspaceDto request,
            CancellationToken cancellationToken = default)
        {
            ValidateRequest(request);

            var name = request.Name.Trim();
            var slug = request.Slug.Trim().ToLowerInvariant();

            if (name.Length < 2)
            {
                throw new BusinessRuleException(
                    "Workspace name must contain at least 2 characters.");
            }

            if (await _repository.SlugExistsAsync(
                slug, cancellationToken))
            {
                throw new BusinessRuleException(
                    "Workspace slug is already in use.");
            }

            var now = DateTime.UtcNow;

            var workspace = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = slug,
                IsActive = true,
                CreatedAt = now
            };

            var membership = new WorkspaceMember
            {
                Id = Guid.NewGuid(),
                WorkspaceId = workspace.Id,
                Workspace = workspace,
                UserId = userId,
                Role = WorkspaceRole.Owner,
                IsActive = true,
                CreatedAt = now
            };

            workspace.Members.Add(membership);

            await _repository.AddAsync(
                workspace,
                cancellationToken);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return MapToDto(
                workspace,
                WorkspaceRole.Owner);
        }

        public async Task<WorkspaceDto?> UpdateAsync(
            Guid workspaceId,
            Guid userId,
            UpdateWorkspaceDto request,
            CancellationToken cancellationToken = default)
        {
            ValidateRequest(request);

            var membership = await _repository
                .GetMembershipAsync(
                    workspaceId,
                    userId,
                    cancellationToken);

            if (membership is null)
            {
                return null;
            }

            if (membership.Role != WorkspaceRole.Owner)
            {
                throw new UnauthorizedAccessException(
                    "Only the workspace owner can update the workspace.");
            }

            var name = request.Name.Trim();

            if (name.Length < 2)
            {
                throw new BusinessRuleException(
                    "Workspace name must contain at least 2 characters.");
            }

            membership.Workspace.Name = name;
            membership.Workspace.UpdatedAt = DateTime.UtcNow;

            await _repository.SaveChangesAsync(
                cancellationToken);

            return MapToDto(
                membership.Workspace,
                membership.Role);
        }

        private static WorkspaceDto MapToDto(
            Workspace workspace,
            WorkspaceRole role)
        {
            return new WorkspaceDto
            {
                Id = workspace.Id,
                Name = workspace.Name,
                Slug = workspace.Slug,
                IsActive = workspace.IsActive,
                Role = role,
                CreatedAt = workspace.CreatedAt,
                UpdatedAt = workspace.UpdatedAt
            };
        }

        private static void ValidateRequest(object request)
        {
            var results = new List<ValidationResult>();

            var isValid = Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                results,
                validateAllProperties: true);

            if (!isValid)
            {
                throw new BusinessRuleException(
                    string.Join(" ", results.Select(
                        x => x.ErrorMessage)));
            }
        }
    }
}
