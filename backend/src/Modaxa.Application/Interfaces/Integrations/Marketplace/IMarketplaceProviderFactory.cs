using Modaxa.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.Interfaces.Integrations.Marketplace
{
    public interface IMarketplaceProviderFactory
    {
        IMarketplaceProvider GetProvider(
            MarketplaceProvider provider);

        bool IsSupported(
            MarketplaceProvider provider);

        IReadOnlyCollection<MarketplaceProvider>
            GetSupportedProviders();
    }
}
