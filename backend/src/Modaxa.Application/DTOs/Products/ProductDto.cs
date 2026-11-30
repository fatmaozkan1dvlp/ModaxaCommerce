using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Products
{
    public class ProductDto
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? SKU { get; set; }

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public string Currency { get; set; } = "TRY";

        public ProductStatus Status { get; set; }

        public string? ShopierProductId { get; set; }

        public Guid? CategoryId { get; set; }

        public string? CategoryName { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public List<ProductImageDto> Images { get; set; } = new();
    }
}
