using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplaceCategoryDto
    {
        public string ExternalCategoryId { get; set; }
            = string.Empty;

        public string Name { get; set; }
            = string.Empty;

        public string? ParentExternalCategoryId { get; set; }

        public int Placement { get; set; }
    }
}
