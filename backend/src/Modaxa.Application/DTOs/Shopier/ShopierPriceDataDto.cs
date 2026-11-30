using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Modaxa.Application.DTOs.Shopier
{
    public class ShopierPriceDataDto
    {
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = string.Empty;

        [JsonPropertyName("price")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal Price { get; set; }

        [JsonPropertyName("discount")]
        public bool Discount { get; set; }

        [JsonPropertyName("discountedPrice")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal DiscountedPrice { get; set; }

        [JsonPropertyName("shippingPrice")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal ShippingPrice { get; set; }

        [JsonPropertyName("vatPercent")]
        public string? VatPercent { get; set; }
    }
}
