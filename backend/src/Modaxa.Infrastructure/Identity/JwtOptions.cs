using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Identity
{
    public class JwtOptions
    {
        public const string SectionName = "Jwt";

        public string Issuer { get; set; } = string.Empty;

        public string Audience { get; set; } = string.Empty;

        public string SecretKey { get; set; } = string.Empty;

        public int AccessTokenExpirationMinutes { get; set; } = 15;

        public int RefreshTokenExpirationDays { get; set; } = 7;
        public int MaxSessionLifetimeDays { get; set; } = 30;
    }
}
