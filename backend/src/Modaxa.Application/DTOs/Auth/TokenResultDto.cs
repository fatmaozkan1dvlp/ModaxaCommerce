using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class TokenResultDto
    {
        public string AccessToken { get; set; } = string.Empty;

        public DateTime AccessTokenExpiresAt { get; set; }

        public string RefreshToken { get; set; } = string.Empty;

        public DateTime RefreshTokenExpiresAt { get; set; }
    }
}
