using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Exceptions;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class MarketplaceReconciliationCandidatePolicyTests
{
    private static Product Product() => new()
    {
        Name = "Sample Product",
        Price = 150.00m,
        Currency = "TRY"
    };

    private static MarketplaceProductDto Remote() => new()
    {
        ExternalProductId = "shopier-123",
        Title = "Sample Product",
        Price = 150.00m,
        Currency = "TRY"
    };

    [Fact]
    public void MatchingCandidate_IsAccepted()
    {
        MarketplaceReconciliationCandidatePolicy.EnsureMatches(
            Product(), new ProductListing(), Remote());
    }

    [Fact]
    public void WrongTitle_IsRejected()
    {
        var remote = Remote();
        remote.Title = "Different Product";

        Assert.Throws<BusinessRuleException>(() =>
            MarketplaceReconciliationCandidatePolicy.EnsureMatches(
                Product(), new ProductListing(), remote));
    }

    [Fact]
    public void WrongPrice_IsRejected()
    {
        var remote = Remote();
        remote.Price = 200;

        Assert.Throws<BusinessRuleException>(() =>
            MarketplaceReconciliationCandidatePolicy.EnsureMatches(
                Product(), new ProductListing(), remote));
    }

    [Fact]
    public void WrongCurrency_IsRejected()
    {
        var remote = Remote();
        remote.Currency = "USD";

        Assert.Throws<BusinessRuleException>(() =>
            MarketplaceReconciliationCandidatePolicy.EnsureMatches(
                Product(), new ProductListing(), remote));
    }

    [Fact]
    public void ExplicitListingOverrides_AreUsed()
    {
        var listing = new ProductListing
        {
            TitleOverride = "Store Product",
            PriceOverride = 175,
            CurrencyOverride = "TRY"
        };
        var remote = Remote();
        remote.Title = "Store Product";
        remote.Price = 175;

        MarketplaceReconciliationCandidatePolicy.EnsureMatches(
            Product(), listing, remote);
    }

    [Fact]
    public void OversizedRemoteUrl_IsRejected()
    {
        var remote = Remote();
        remote.ExternalProductUrl =
            "https://example.com/" + new string('x', 2048);

        Assert.Throws<BusinessRuleException>(() =>
            MarketplaceReconciliationCandidatePolicy.EnsureMatches(
                Product(), new ProductListing(), remote));
    }
}
