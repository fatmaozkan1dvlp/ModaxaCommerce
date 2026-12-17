using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Application.Services;

/// <summary>
/// Fail-closed checks before a manually selected remote listing can be linked
/// to a local unresolved publishing attempt. These checks do not prove identity:
/// the operator must still select the correct remote product ID.
/// </summary>
public static class MarketplaceReconciliationCandidatePolicy
{
    public static void EnsureMatches(
        Product product,
        ProductListing listing,
        MarketplaceProductDto remote)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(remote);

        var expectedTitle = listing.TitleOverride ?? product.Name;
        var expectedPrice = listing.PriceOverride ?? product.Price;
        var expectedCurrency = listing.CurrencyOverride ?? product.Currency;

        if (string.IsNullOrWhiteSpace(remote.ExternalProductId) ||
            remote.ExternalProductId.Length > 100 ||
            string.IsNullOrWhiteSpace(remote.Title) ||
            !string.Equals(
                remote.Title.Trim(),
                expectedTitle.Trim(),
                StringComparison.OrdinalIgnoreCase) ||
            remote.Price != expectedPrice ||
            !string.Equals(
                remote.Currency,
                expectedCurrency,
                StringComparison.Ordinal) ||
            (remote.ExternalProductUrl?.Length ?? 0) > 2048)
        {
            throw new BusinessRuleException(
                "The selected remote product does not match the unresolved listing. " +
                "Verify the remote product ID, title, price and currency.");
        }
    }
}
