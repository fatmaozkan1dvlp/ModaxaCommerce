using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Modaxa.Application.DTOs.Shopier
{
    public class ShopierCreatePriceDataDto
    {
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = "TRY";

        [JsonPropertyName("price")]
        [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
        public decimal Price { get; set; }
    }
}
