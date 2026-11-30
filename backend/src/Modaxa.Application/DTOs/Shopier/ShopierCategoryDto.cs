using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Modaxa.Application.DTOs.Shopier
{
    public class ShopierCategoryDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        [JsonPropertyName("placement")]
        public int Placement { get; set; }
    }
}
