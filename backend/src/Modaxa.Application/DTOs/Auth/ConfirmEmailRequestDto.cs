using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Auth
{
    public class ConfirmEmailRequestDto
    {
        public Guid UserId { get; set; }

        [Required]
        [StringLength(4096)]
        public string Token { get; set; } = string.Empty;
    }
}
