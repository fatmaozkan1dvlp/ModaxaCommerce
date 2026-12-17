using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Integrations.Marketplace
{
    public sealed class MarketplaceProviderFactory
    : IMarketplaceProviderFactory
    {
        private readonly IReadOnlyDictionary<
            MarketplaceProvider,
            IMarketplaceProvider> _providers;

        public MarketplaceProviderFactory(
            IEnumerable<IMarketplaceProvider> providers)
        {
            _providers = providers.ToDictionary(
                provider => provider.Provider);
        }

        public IMarketplaceProvider GetProvider(
            MarketplaceProvider provider)
        {
            if (!_providers.TryGetValue(
                provider, out var implementation))
            {
                throw new BusinessRuleException(
                    $"Marketplace provider '{provider}' is not supported.");
            }

            return implementation;
        }

        public bool IsSupported(
            MarketplaceProvider provider)
        {
            return _providers.ContainsKey(provider);
        }

        public IReadOnlyCollection<MarketplaceProvider>
            GetSupportedProviders()
        {
            return _providers.Keys.ToArray();
        }
    }
}
