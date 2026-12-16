using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Services.Email
{
    public class EmailOptions
    {
        public const string SectionName = "Email";

        public string Host { get; set; } = string.Empty;

        public int Port { get; set; } = 587;

        public string SenderName { get; set; } = string.Empty;

        public string SenderEmail { get; set; } = string.Empty;

        public string? Username { get; set; }

        public string? Password { get; set; }

        public string SecurityMode { get; set; } = "StartTls";
    }
}
