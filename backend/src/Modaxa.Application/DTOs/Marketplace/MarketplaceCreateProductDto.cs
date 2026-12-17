using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplaceCreateProductDto
    {
        public Guid ProductId { get; set; }

        public Guid ListingId { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string Description { get; set; }
            = string.Empty;

        public string? SKU { get; set; }

        public decimal Price { get; set; }

        public string Currency { get; set; }
            = "TRY";

        public int Stock { get; set; }

        public string ProductType { get; set; }
            = "physical";

        public List<MarketplaceImageDto> Images { get; set; }
            = new();

        public List<string> ExternalCategoryIds { get; set; }
            = new();
    }
}
