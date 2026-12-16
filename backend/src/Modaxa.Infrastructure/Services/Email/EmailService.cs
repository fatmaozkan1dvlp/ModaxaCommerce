using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Modaxa.Application.Interfaces.Email;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Services.Email
{
    public class EmailService : IEmailService
    {
        private readonly EmailOptions _options;

        public EmailService(IOptions<EmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(
            string recipientEmail,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default)
        {
            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(
                    _options.SenderName,
                    _options.SenderEmail));

            message.To.Add(
                MailboxAddress.Parse(recipientEmail));

            message.Subject = subject;

            message.Body = new BodyBuilder
            {
                HtmlBody = htmlBody
            }.ToMessageBody();

            var securityMode = _options.SecurityMode switch
            {
                "None" => SecureSocketOptions.None,
                "StartTls" => SecureSocketOptions.StartTls,
                "SslOnConnect" => SecureSocketOptions.SslOnConnect,

                _ => throw new InvalidOperationException(
                    "Invalid SMTP security mode.")
            };

            using var client = new SmtpClient();

            client.Timeout = 30000;

            await client.ConnectAsync(
                _options.Host,
                _options.Port,
                securityMode,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_options.Username))
            {
                await client.AuthenticateAsync(
                    _options.Username,
                    _options.Password ?? string.Empty,
                    cancellationToken);
            }

            await client.SendAsync(
    message,
    cancellationToken: cancellationToken);

            await client.DisconnectAsync(
                true,
                cancellationToken);
        }
    }
}
