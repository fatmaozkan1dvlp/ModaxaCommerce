using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Authorization
{
    public interface ILegacyShopierAccessService
    {
        Task EnsureAccessAsync(
            Guid workspaceId,
            Guid userId,
            CancellationToken cancellationToken = default);
    }
}
