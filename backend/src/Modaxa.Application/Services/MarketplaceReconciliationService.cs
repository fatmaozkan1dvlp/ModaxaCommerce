using Modaxa.Application.DTOs.Products;
using Modaxa.Application.Interfaces.Authorization;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Application.Interfaces.Repositories;
using Modaxa.Application.Interfaces.Services;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Application.Services;

/// <summary>
/// Manual, read-only remote verification. Never creates a remote product.
/// Only the configured development Shopier workspace owner can use this bridge.
/// </summary>
public sealed class MarketplaceReconciliationService(
    ILegacyShopierAccessService access,
    ILegacyShopierStoreContextResolver resolver,
    IMarketplaceProviderFactory providerFactory,
    IStoreRepository stores,
    IProductRepository products,
    IProductListingRepository listings)
    : IMarketplaceReconciliationService
{
    public async Task<ProductPublishResultDto?> ReconcileAsync(
        Guid workspaceId,
        Guid userId,
        Guid storeId,
        Guid listingId,
        string remoteProductId,
        CancellationToken cancellationToken = default)
    {
        await access.EnsureAccessAsync(
            workspaceId, userId, cancellationToken);

        if (string.IsNullOrWhiteSpace(remoteProductId) ||
            remoteProductId.Trim().Length > 100)
        {
            throw new BusinessRuleException("A valid remote product ID is required.");
        }

        var context = resolver.Resolve(workspaceId, storeId);

        var store = await stores.GetByIdAsync(
            workspaceId, storeId, cancellationToken);

        if (store is null || !store.IsActive ||
            store.Provider != context.Provider)
        {
            throw new KeyNotFoundException("Active marketplace store was not found.");
        }

        var listing = await listings.GetByIdAsync(
            workspaceId, listingId, cancellationToken);

        if (listing is null || listing.StoreId != storeId)
            return null;

        if (listing.Status is not
            (ProductListingStatus.RequiresReview or ProductListingStatus.Pending))
        {
            throw new BusinessRuleException(
                "Only unresolved or pending listings can be reconciled.");
        }

        if (!string.IsNullOrWhiteSpace(listing.ExternalProductId))
        {
            throw new BusinessRuleException(
                "This listing already has a remote product ID.");
        }

        var product = await products.GetByIdAsync(
            workspaceId, listing.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException("Catalog product was not found.");

        var externalId = remoteProductId.Trim();

        var alreadyLinked = await listings.GetByExternalIdAsync(
            workspaceId, storeId, externalId, cancellationToken);

        if (alreadyLinked is not null && alreadyLinked.Id != listing.Id)
        {
            throw new BusinessRuleException(
                "This remote product ID is already linked to a different listing.");
        }

        // Read remote data BEFORE changing local state. This call cannot publish.
        var provider = providerFactory.GetProvider(context.Provider);
        if (!provider.Capabilities.SupportsProductRead)
        {
            throw new BusinessRuleException(
                "This marketplace does not support remote product verification.");
        }

        var remoteProducts = await provider.GetProductsAsync(
            context, cancellationToken);

        var candidate = remoteProducts.SingleOrDefault(
            x => string.Equals(
                x.ExternalProductId,
                externalId,
                StringComparison.OrdinalIgnoreCase));

        if (candidate is null)
        {
            throw new BusinessRuleException(
                "The specified remote product could not be verified.");
        }

        MarketplaceReconciliationCandidatePolicy.EnsureMatches(
            product, listing, candidate);

        var now = DateTimeOffset.UtcNow;
        listing.ExternalProductId = candidate.ExternalProductId;
        listing.ExternalProductUrl = candidate.ExternalProductUrl;
        listing.Status = ProductListingStatus.Published;
        listing.PublishedAt = candidate.ExternalCreatedAt ?? now;
        listing.LastSyncedAt = now;
        listing.ExternalCreatedAt = candidate.ExternalCreatedAt;
        listing.ExternalUpdatedAt = candidate.ExternalUpdatedAt;
        listing.LastPublishError = null;
        listing.UpdatedAt = now.UtcDateTime;

        // Temporary legacy compatibility; remove when the catalog and listing
        // state models are fully separated in the next migration.
        product.ShopierProductId = candidate.ExternalProductId;
        product.ShopierUrl = candidate.ExternalProductUrl;
        product.Status = ProductStatus.Published;
        product.PublishedAt = listing.PublishedAt.Value.UtcDateTime;
        product.LastSyncedAt = now;
        product.LastPublishError = null;
        product.UpdatedAt = now.UtcDateTime;

        // The repositories share the same scoped AppDbContext.
        // RowVersion detects concurrent changes to this listing.
        await listings.SaveChangesAsync(cancellationToken);

        return new ProductPublishResultDto
        {
            ProductId = product.Id,
            Success = true,
            RequiresReview = false,
            ShopierProductId = candidate.ExternalProductId,
            ShopierUrl = candidate.ExternalProductUrl,
            Status = product.Status,
            PublishedAt = product.PublishedAt,
            Message = "Remote product verified and linked; no remote product was created."
        };
    }
}
