using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplaceCapabilities
    {
        public bool SupportsProductRead { get; init; }

        public bool SupportsProductCreate { get; init; }

        public bool SupportsProductUpdate { get; init; }

        public bool SupportsProductDelete { get; init; }

        public bool SupportsCategoryRead { get; init; }

        public bool SupportsOrderRead { get; init; }

        public bool SupportsImageUpload { get; init; }

        public bool SupportsRemoteImageUrls { get; init; }

        public bool SupportsVariants { get; init; }

        public bool SupportsStockUpdate { get; init; }

        public bool SupportsPriceUpdate { get; init; }

        public bool SupportsAsyncPublishing { get; init; }

        public int? MaxImagesPerProduct { get; init; }
    }
}
