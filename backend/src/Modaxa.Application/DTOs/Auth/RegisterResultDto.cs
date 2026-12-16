using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class RegisterResultDto
    {
        public bool Success { get; set; }

        public UserDto? User { get; set; }

        public List<string> Errors { get; set; } = new();
    }
}
