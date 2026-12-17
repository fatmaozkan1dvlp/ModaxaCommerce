using Modaxa.Domain.Common;
using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Entities
{
    public class Store : BaseEntity
    {
        public Guid WorkspaceId { get; set; }

        public Workspace Workspace { get; set; } = null!;

        public MarketplaceProvider Provider { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? ExternalStoreId { get; set; }

        public string? StoreUrl { get; set; }

        public StoreStatus Status { get; set; }
            = StoreStatus.PendingConnection;

        public bool IsActive { get; set; } = true;

        public DateTimeOffset? ConnectedAt { get; set; }

        public DateTimeOffset? LastSyncedAt { get; set; }

        public StoreCredential? Credential { get; set; }

        public ICollection<ProductListing> Listings 
        { get; set; } = new List<ProductListing>();
    }
}
