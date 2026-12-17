using Modaxa.Domain.Common;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Entities
{
    public class ProductListing : BaseEntity
    {
        public Guid WorkspaceId { get; set; }

        public Guid ProductId { get; set; }

        public Product Product { get; set; } = null!;

        public Guid StoreId { get; set; }

        public Store Store { get; set; } = null!;

        public string? ExternalProductId { get; set; }

        public string? ExternalProductUrl { get; set; }

        public string? TitleOverride { get; set; }

        public string? DescriptionOverride { get; set; }

        public decimal? PriceOverride { get; set; }

        public int? StockOverride { get; set; }

        public string? CurrencyOverride { get; set; }

        public ProductListingStatus Status { get; set; }
            = ProductListingStatus.Draft;

        public string? LastPublishError { get; set; }

        public DateTimeOffset? PublishedAt { get; set; }

        public DateTimeOffset? LastSyncedAt { get; set; }

        public DateTimeOffset? ExternalCreatedAt { get; set; }

        public DateTimeOffset? ExternalUpdatedAt { get; set; }

        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }
}
