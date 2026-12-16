using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Authorization
{
    public class LegacyShopierAccessService
    : ILegacyShopierAccessService
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly IWorkspaceAuthorizationService _authorization;

        public LegacyShopierAccessService(
            IConfiguration configuration,
            IHostEnvironment environment,
            IWorkspaceAuthorizationService authorization)
        {
            _configuration = configuration;
            _environment = environment;
            _authorization = authorization;
        }

        public async Task EnsureAccessAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            if (!_environment.IsDevelopment())
            {
                throw new UnauthorizedAccessException(
                    "Legacy Shopier access is disabled.");
            }

            var configuredId = _configuration[
                "Shopier:LegacyWorkspaceId"];

            if (!Guid.TryParse(configuredId, out var allowedId) ||
                allowedId == Guid.Empty ||
                workspaceId != allowedId)
            {
                throw new UnauthorizedAccessException(
                    "Shopier access is not available for this workspace.");
            }

            await _authorization.EnsurePermissionAsync(
                workspaceId,
                userId,
                WorkspacePermission.ManageWorkspace,
                cancellationToken);
        }
    }
}
