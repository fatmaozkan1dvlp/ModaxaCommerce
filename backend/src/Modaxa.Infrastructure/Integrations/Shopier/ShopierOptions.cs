using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Integrations.Shopier
{
    public class ShopierOptions
    {
        public const string SectionName = "Shopier";

        public string BaseUrl { get; set; } =
            "https://api.shopier.com/v1/";

        public string AccessToken { get; set; } =
            string.Empty;

        public int TimeoutSeconds { get; set; } = 30;
    }
}
