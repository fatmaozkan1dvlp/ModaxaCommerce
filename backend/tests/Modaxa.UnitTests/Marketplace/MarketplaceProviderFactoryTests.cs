using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Integrations.Marketplace;
using Xunit;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.UnitTests.Marketplace
{
    public class MarketplaceProviderFactoryTests
    {
        private readonly MarketplaceProviderFactory _factory =
            new(new IMarketplaceProvider[]
            {
            new FakeMarketplaceProvider()
            });

        [Fact]
        public void ShouldResolveShopier()
        {
            var provider = _factory.GetProvider(
                MarketplaceProvider.Shopier);

            Assert.IsType<FakeMarketplaceProvider>(provider);
        }

        [Fact]
        public void ShouldReportShopierAsSupported()
        {
            Assert.True(
                _factory.IsSupported(MarketplaceProvider.Shopier));
        }

        [Fact]
        public void ShouldRejectUnsupportedMarketplace()
        {
            Assert.False(
                _factory.IsSupported(MarketplaceProvider.Trendyol));

            Assert.Throws<BusinessRuleException>(() =>
                _factory.GetProvider(MarketplaceProvider.Trendyol));
        }

        [Fact]
        public void ShouldReturnOnlyRegisteredProviders()
        {
            var providers = _factory.GetSupportedProviders();

            Assert.Single(providers);
            Assert.Contains(MarketplaceProvider.Shopier, providers);
        }

        [Fact]
        public async Task FakeProvider_ShouldPublishWithoutHttp()
        {
            var provider = _factory.GetProvider(
                MarketplaceProvider.Shopier);

            var context = new MarketplaceStoreContext(
                Guid.NewGuid(),
                Guid.NewGuid(),
                MarketplaceProvider.Shopier);

            var request = new MarketplaceCreateProductDto
            {
                ProductId = Guid.NewGuid(),
                ListingId = Guid.NewGuid(),
                Title = "Test Product",
                Description = "Test description",
                Price = 100,
                Stock = 5,
                Currency = "TRY"
            };

            var result = await provider.CreateProductAsync(
                context,
                request,
                TestContext.Current.CancellationToken);

            Assert.True(result.Success);
            Assert.Equal(
                MarketplacePublishOutcome.Published,
                result.Outcome);
            Assert.Equal(
                "fake-product-123",
                result.ExternalProductId);
        }

        [Fact]
        public void ShouldRejectDuplicateProviderRegistration()
        {
            Assert.Throws<ArgumentException>(() =>
                new MarketplaceProviderFactory(
                    new IMarketplaceProvider[]
                    {
                    new FakeMarketplaceProvider(),
                    new FakeMarketplaceProvider()
                    }));
        }
    }
}
