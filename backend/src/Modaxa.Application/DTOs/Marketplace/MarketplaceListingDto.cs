using Modaxa.Domain.Enums;

namespace Modaxa.Application.DTOs.Marketplace;

public sealed record MarketplaceListingDto(
    Guid Id,
    Guid WorkspaceId,
    Guid ProductId,
    Guid StoreId,
    string? ExternalProductId,
    string? ExternalProductUrl,
    ProductListingStatus Status,
    string? LastPublishError,
    DateTimeOffset? PublishedAt,
    DateTimeOffset? LastSyncedAt);
