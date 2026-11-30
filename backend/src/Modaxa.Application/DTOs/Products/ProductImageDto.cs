using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Products
{
    public class ProductImageDto
    {
        public Guid Id { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string? RemoteUrl { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsMainImage { get; set; }
    }
}
