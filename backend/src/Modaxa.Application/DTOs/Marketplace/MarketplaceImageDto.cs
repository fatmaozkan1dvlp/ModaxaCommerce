using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplaceImageDto
    {
        public string? ExternalMediaId { get; set; }

        public string Url { get; set; }
            = string.Empty;

        public int Placement { get; set; }

        public bool IsMainImage { get; set; }
    }
}
