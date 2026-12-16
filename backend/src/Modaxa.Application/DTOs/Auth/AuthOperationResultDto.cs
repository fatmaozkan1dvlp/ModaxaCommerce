using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class AuthOperationResultDto
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public List<string> Errors { get; set; } = new();
    }
}
