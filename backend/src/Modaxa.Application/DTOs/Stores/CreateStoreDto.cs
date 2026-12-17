using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Stores
{
    public class CreateStoreDto
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [EnumDataType(typeof(MarketplaceProvider))]
        public MarketplaceProvider Provider { get; set; }
    }
}
