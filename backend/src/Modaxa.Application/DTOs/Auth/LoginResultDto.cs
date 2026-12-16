using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class LoginResultDto
    {
        public bool Success { get; set; }

        public UserDto? User { get; set; }

        public TokenResultDto? Tokens { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
