using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Authentication
{
    public interface ISessionLockService
    {
        Task AcquireAsync(
            Guid sessionId,
            CancellationToken cancellationToken = default);
    }
}
