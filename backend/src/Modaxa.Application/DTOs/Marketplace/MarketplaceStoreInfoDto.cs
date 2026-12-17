using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplaceStoreInfoDto
    {
        public string ExternalStoreId { get; set; }
            = string.Empty;

        public string Name { get; set; }
            = string.Empty;

        public string? StoreUrl { get; set; }
    }
}
