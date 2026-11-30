using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Modaxa.Application.DTOs.Shopier
{
    public class ShopierCreateProductDto
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = "physical";

        [JsonPropertyName("media")]
        public List<ShopierCreateMediaDto> Media { get; set; } = new();

        [JsonPropertyName("priceData")]
        public ShopierCreatePriceDataDto PriceData { get; set; } = new();

        [JsonPropertyName("stockQuantity")]
        public int StockQuantity { get; set; }

        [JsonPropertyName("shippingPayer")]
        public string ShippingPayer { get; set; } = "sellerPays";

        [JsonPropertyName("dispatchDuration")]
        public int DispatchDuration { get; set; } = 3;

        [JsonPropertyName("customListing")]
        public bool CustomListing { get; set; }
    }
}
