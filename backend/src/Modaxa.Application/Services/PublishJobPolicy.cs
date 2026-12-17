using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Application.Services;

/// <summary>
/// Provider-independent invariants for queuing a create operation.
/// The marketplace adapter performs stricter provider-specific validation
/// before any remote request. This policy never sends a network request.
/// </summary>
public static class PublishJobPolicy
{
    public static void EnsureCanQueue(
        Product product,
        ProductListing? listing,
        IReadOnlyCollection<PublishJob> existingJobs)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(existingJobs);

        if (string.IsNullOrWhiteSpace(product.Name) ||
            product.Name.Trim().Length > 250 ||
            product.Price <= 0 ||
            product.Stock < 0 ||
            string.IsNullOrWhiteSpace(product.Currency) ||
            product.Currency.Length != 3)
        {
            throw new BusinessRuleException("Catalog product is not valid for publishing.");
        }

        if (product.Images.Count == 0)
            throw new BusinessRuleException("Product requires at least one image.");

        if (product.Images.Any(x =>
            string.IsNullOrWhiteSpace(x.RemoteUrl) ||
            x.RemoteUrl.Length > 2048 ||
            !Uri.TryCreate(x.RemoteUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrWhiteSpace(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo)))
        {
            throw new BusinessRuleException("Product images must use valid HTTPS URLs.");
        }

        if (listing is not null &&
            (listing.Status is not
                (ProductListingStatus.Draft or ProductListingStatus.Failed) ||
             !string.IsNullOrWhiteSpace(listing.ExternalProductId)))
        {
            throw new BusinessRuleException(
                "Listing is already published, pending or requires manual review.");
        }

        if (existingJobs.Any(x => x.Status is
            PublishJobStatus.Queued or
            PublishJobStatus.Processing or
            PublishJobStatus.RequiresReview))
        {
            throw new BusinessRuleException(
                "An unfinished or unresolved publishing job already exists.");
        }
    }
}
