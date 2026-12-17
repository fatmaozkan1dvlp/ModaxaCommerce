using System;
using System.Collections.Generic;
using System.Text;
using Modaxa.Domain.Common;
using Modaxa.Domain.Enums;

namespace Modaxa.Domain.Entities
{
    public class Product : BaseEntity
    {
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string? SKU { get; set; }

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public string Currency { get; set; } = "TRY";

        public ProductStatus Status { get; set; } =
            ProductStatus.Draft;

        // Shopier bilgileri
        public string? ShopierProductId { get; set; }

        public string? ShopierUrl { get; set; }

        public string ProductType { get; set; } = "physical";

        public string? ShopierStockStatus { get; set; }

        // Fiyat ve indirim bilgileri
        public bool HasDiscount { get; set; }

        public decimal? DiscountedPrice { get; set; }

        public decimal ShippingPrice { get; set; }

        public decimal? VatPercent { get; set; }

        // Kargo bilgileri
        public string? ShippingPayer { get; set; }

        public int? DispatchDuration { get; set; }

        // Özel ürün bilgileri
        public bool CustomListing { get; set; }

        public string? CustomNote { get; set; }

        // Shopier tarihleri
        public DateTimeOffset? ShopierCreatedAt { get; set; }

        public DateTimeOffset? ShopierUpdatedAt { get; set; }

        public DateTimeOffset? LastSyncedAt { get; set; }

        // Yayınlama bilgileri
        public string? LastPublishError { get; set; }

        public DateTime? PublishedAt { get; set; }

        // Mevcut kategori ilişkisi (geçici)
        public Guid? CategoryId { get; set; }

        public Category? Category { get; set; }
        public Guid WorkspaceId { get; set; }

        public Workspace Workspace { get; set; }= null!;

        // Çoklu kategori ilişkisi
        public ICollection<ProductCategory> ProductCategories
        { get; set; } = new List<ProductCategory>();

        // Ürün fotoğrafları
        public ICollection<ProductImage> Images
        { get; set; } = new List<ProductImage>();

        public ICollection<ProductListing> Listings
        { get; set; }= new List<ProductListing>();
    }
}
