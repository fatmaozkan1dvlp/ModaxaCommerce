using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Modaxa.Application.DTOs.Products
{
    public class CreateProductDto
    {
        [Required]
        [StringLength(250)]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [StringLength(100)]
        public string? SKU { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99",
            ParseLimitsInInvariantCulture = true,
            ConvertValueInInvariantCulture = true)]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue)]
        public int Stock { get; set; }

        [Required]
        [RegularExpression("^[A-Z]{3}$")]
        public string Currency { get; set; } = "TRY";

        public Guid? CategoryId { get; set; }
    }
}
