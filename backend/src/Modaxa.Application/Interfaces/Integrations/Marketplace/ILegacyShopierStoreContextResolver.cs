using Modaxa.Application.DTOs.Marketplace;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Integrations.Marketplace
{
    public interface ILegacyShopierStoreContextResolver
    {
        MarketplaceStoreContext Resolve(Guid workspaceId, Guid? storeId = null);
    }

}
