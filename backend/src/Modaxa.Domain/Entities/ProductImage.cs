using System;
using System.Collections.Generic;
using System.Text;
using Modaxa.Domain.Common;

namespace Modaxa.Domain.Entities
{
    public class ProductImage : BaseEntity
    {
        public Guid ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public string? ShopierMediaId { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string? FilePath { get; set; }

        public string? RemoteUrl { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsMainImage { get; set; }
    }
}
