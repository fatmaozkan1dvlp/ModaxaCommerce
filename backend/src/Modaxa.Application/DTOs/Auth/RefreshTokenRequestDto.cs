using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class RefreshTokenRequestDto
    {
        [Required]
        [StringLength(512)]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
