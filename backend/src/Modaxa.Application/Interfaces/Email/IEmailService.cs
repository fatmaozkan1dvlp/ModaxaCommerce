using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Email
{
    public interface IEmailService
    {
        Task SendAsync(
            string recipientEmail,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default);
    }
}
