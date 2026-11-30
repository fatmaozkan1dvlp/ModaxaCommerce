using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Modaxa.Application.DTOs.Shopier
{
    public class ShopierProductDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("dateCreated")]
        public string DateCreated { get; set; } = string.Empty;

        [JsonPropertyName("dateUpdated")]
        public string DateUpdated { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("media")]
        public List<ShopierMediaDto> Media { get; set; } = new();

        [JsonPropertyName("priceData")]
        public ShopierPriceDataDto PriceData { get; set; } = new();

        [JsonPropertyName("stockStatus")]
        public string StockStatus { get; set; } = string.Empty;

        [JsonPropertyName("stockQuantity")]
        public int StockQuantity { get; set; }

        [JsonPropertyName("shippingPayer")]
        public string ShippingPayer { get; set; } = string.Empty;

        [JsonPropertyName("categories")]
        public List<JsonElement> Categories { get; set; } = new();

        [JsonPropertyName("variants")]
        public List<JsonElement> Variants { get; set; } = new();

        [JsonPropertyName("options")]
        public List<JsonElement> Options { get; set; } = new();

        [JsonPropertyName("singleOption")]
        public bool SingleOption { get; set; }

        [JsonPropertyName("customListing")]
        public bool CustomListing { get; set; }

        [JsonPropertyName("customNote")]
        public string CustomNote { get; set; } = string.Empty;

        [JsonPropertyName("placementScore")]
        public string PlacementScore { get; set; } = string.Empty;

        [JsonPropertyName("dispatchDuration")]
        public int DispatchDuration { get; set; }
    }
}
