
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplaceProductDto
    {
        public string ExternalProductId { get; set; } = string.Empty;
        public string? ExternalProductUrl { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? SKU { get; set; }
        public decimal Price { get; set; }
        public bool HasDiscount { get; set; }
        public decimal? DiscountedPrice { get; set; }
        public decimal ShippingPrice { get; set; }
        public decimal? VatPercent { get; set; }
        public string? ShippingPayer { get; set; }
        public int? DispatchDuration { get; set; }
        public bool CustomListing { get; set; }
        public string? CustomNote { get; set; }
        public string Currency { get; set; } = "TRY";
        public int Stock { get; set; }
        public string? ExternalStatus { get; set; }
        public string ProductType { get; set; } = "physical";
        public DateTimeOffset? ExternalCreatedAt { get; set; }
        public DateTimeOffset? ExternalUpdatedAt { get; set; }
        public List<MarketplaceImageDto> Images { get; set; } = new();
        public List<string> ExternalCategoryIds { get; set; } = new();

    }
}
