using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Modaxa.Application.DTOs.Shopier
{
    public class ShopierMediaDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        [JsonPropertyName("placement")]
        public int Placement { get; set; }
    }
}
