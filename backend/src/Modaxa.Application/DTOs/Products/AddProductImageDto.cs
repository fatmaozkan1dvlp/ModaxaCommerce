using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Products
{
    public class AddProductImageDto
    {
        [Required]
        [StringLength(2048)]
        [Url]
        public string RemoteUrl { get; set; } = string.Empty;
    }
}
