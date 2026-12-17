using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Stores
{
    public class StoreDto
    {
        public Guid Id { get; set; }

        public Guid WorkspaceId { get; set; }

        public MarketplaceProvider Provider { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? ExternalStoreId { get; set; }

        public string? StoreUrl { get; set; }

        public StoreStatus Status { get; set; }

        public bool IsActive { get; set; }

        public DateTimeOffset? ConnectedAt { get; set; }

        public DateTimeOffset? LastSyncedAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
