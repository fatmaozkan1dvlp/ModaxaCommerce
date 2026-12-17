using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public sealed record MarketplaceStoreContext(
    Guid WorkspaceId,
    Guid StoreId,
    MarketplaceProvider Provider);
}
