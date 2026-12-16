using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Authentication
{
    public interface ISessionService
    {
        Task<bool> IsSessionActiveAsync(
            Guid userId,
            Guid sessionId,
            CancellationToken cancellationToken = default);
    }
}
