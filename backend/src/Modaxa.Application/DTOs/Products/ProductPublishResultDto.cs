using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Products
{
    public class ProductPublishResultDto
    {
        public Guid ProductId { get; set; }

        public bool Success { get; set; }

        public bool RequiresReview { get; set; }

        public string? ShopierProductId { get; set; }

        public string? ShopierUrl { get; set; }

        public ProductStatus Status { get; set; }

        public string? Message { get; set; }

        public DateTime? PublishedAt { get; set; }
    }
}
