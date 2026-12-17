using System.Globalization;
using System.Text.Json;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.DTOs.Shopier;
using Modaxa.Application.Interfaces.Integrations;
using Modaxa.Application.Interfaces.Integrations.Marketplace;
using Modaxa.Domain.Enums;

namespace Modaxa.Infrastructure.Integrations.Marketplace;

public sealed class ShopierMarketplaceProvider : IMarketplaceProvider
{
    private readonly IShopierClient _shopierClient;
    private readonly LegacyShopierStoreGuard _storeGuard;

    public ShopierMarketplaceProvider(IShopierClient shopierClient, LegacyShopierStoreGuard storeGuard)
    {
        _shopierClient = shopierClient;
        _storeGuard = storeGuard;
    }

    public MarketplaceProvider Provider => MarketplaceProvider.Shopier;

    public MarketplaceCapabilities Capabilities { get; } = new()
    {
        SupportsProductRead = true,
        SupportsProductCreate = true,
        SupportsCategoryRead = true,
        SupportsRemoteImageUrls = true,
        MaxImagesPerProduct = 5
    };

    public async Task<MarketplaceStoreInfoDto> GetStoreInfoAsync(MarketplaceStoreContext context,
        CancellationToken cancellationToken = default)
    {
        await _storeGuard.EnsureAccessAsync(context, cancellationToken);
        throw new NotSupportedException("Shopier store identity mapping is not implemented yet.");
    }

    public async Task<IReadOnlyList<MarketplaceCategoryDto>> GetCategoriesAsync(MarketplaceStoreContext context,
        CancellationToken cancellationToken = default)
    {
        await _storeGuard.EnsureAccessAsync(context, cancellationToken);
        var categories = await _shopierClient.GetCategoriesAsync(cancellationToken);
        return categories.Select(category => new MarketplaceCategoryDto
        {
            ExternalCategoryId = category.Id,
            Name = category.Title,
            Placement = category.Placement
        }).ToList();
    }

    public async Task<IReadOnlyList<MarketplaceProductDto>> GetProductsAsync(MarketplaceStoreContext context,
        CancellationToken cancellationToken = default)
    {
        await _storeGuard.EnsureAccessAsync(context, cancellationToken);
        var products = await _shopierClient.GetProductsAsync(cancellationToken);
        return products.Select(MapProduct).ToList();
    }

    public async Task<MarketplacePublishResultDto> CreateProductAsync(MarketplaceStoreContext context,
        MarketplaceCreateProductDto product, CancellationToken cancellationToken = default)
    {
        await _storeGuard.EnsureAccessAsync(context, cancellationToken);
        var validationError = ValidateProduct(product);
        if (validationError is not null)
        {
            return new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Rejected,
                ErrorCode = "VALIDATION_ERROR",
                Message = validationError
            };
        }

        var request = new ShopierCreateProductDto
        {
            Title = product.Title.Trim(),
            Description = product.Description,
            Type = "physical",
            StockQuantity = product.Stock,
            ShippingPayer = "sellerPays",
            DispatchDuration = 3,
            CustomListing = false,
            PriceData = new() { Currency = product.Currency, Price = product.Price },
            Media = product.Images.OrderByDescending(x => x.IsMainImage)
                .ThenBy(x => x.Placement)
                .Select((image, index) => new ShopierCreateMediaDto
                {
                    Type = "image",
                    Url = image.Url,
                    Placement = index + 1
                }).ToList()
        };

        cancellationToken.ThrowIfCancellationRequested();
        ShopierProductDto? created = null;
        try
        {
            created = await _shopierClient.CreateProductAsync(request, cancellationToken);
            if (string.IsNullOrWhiteSpace(created.Id)) return CreateReviewResult();
            return new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Published,
                ExternalProductId = created.Id,
                ExternalProductUrl = created.Url,
                Product = MapProduct(created)
            };
        }
        catch (Exception)
        {
            // Never retry a potentially successful remote create automatically.
            return CreateReviewResult(created);
        }
    }

    private static MarketplacePublishResultDto CreateReviewResult(ShopierProductDto? created = null) => new()
    {
        Outcome = MarketplacePublishOutcome.RequiresReview,
        ExternalProductId = created?.Id,
        ExternalProductUrl = created?.Url,
        ErrorCode = "PUBLISH_OUTCOME_UNKNOWN",
        Message = "The publishing result could not be verified."
    };

    private static string? ValidateProduct(MarketplaceCreateProductDto product)
    {
        if (string.IsNullOrWhiteSpace(product.Title) || product.Title.Trim().Length > 250)
            return "Invalid product title.";
        if (product.Price <= 0 || product.Price > 9999999999999999.99m ||
            decimal.Round(product.Price, 2) != product.Price)
            return "Invalid product price.";
        if (product.Stock < 0) return "Invalid stock quantity.";
        if (product.Currency != "TRY") return "Only TRY is currently supported.";
        if (product.ProductType != "physical") return "Only physical products are supported.";
        if (product.ExternalCategoryIds.Count > 0) return "Category publishing is not implemented yet.";
        if (product.Images.Count is < 1 or > 5) return "Between 1 and 5 images are required.";
        if (product.Images.Count(x => x.IsMainImage) > 1) return "Only one main image is allowed.";
        foreach (var image in product.Images)
        {
            if (string.IsNullOrWhiteSpace(image.Url) || image.Url.Length > 2048 ||
                !Uri.TryCreate(image.Url, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(uri.Host) ||
                !string.IsNullOrEmpty(uri.UserInfo)) return "Invalid image URL.";
        }
        return null;
    }

    private static MarketplaceProductDto MapProduct(ShopierProductDto product)
    {
        var priceData = product.PriceData ?? throw new JsonException("Shopier product price data is missing.");
        var images = (product.Media ?? new())
            .Where(x => string.Equals(x.Type, "image", StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Placement)
            .Select((image, index) => new MarketplaceImageDto
            {
                ExternalMediaId = image.Id,
                Url = image.Url,
                Placement = image.Placement,
                IsMainImage = index == 0
            }).ToList();

        return new MarketplaceProductDto
        {
            ExternalProductId = product.Id,
            ExternalProductUrl = product.Url,
            Title = product.Title,
            Description = product.Description,
            Price = priceData.Price,
            HasDiscount = priceData.Discount,
            DiscountedPrice = priceData.Discount ? priceData.DiscountedPrice : null,
            ShippingPrice = priceData.ShippingPrice,
            VatPercent = ParseVatPercent(priceData.VatPercent),
            ShippingPayer = product.ShippingPayer,
            DispatchDuration = product.DispatchDuration,
            CustomListing = product.CustomListing,
            CustomNote = product.CustomNote,
            Currency = priceData.Currency,
            Stock = product.StockQuantity,
            ExternalStatus = product.StockStatus,
            ProductType = product.Type,
            ExternalCreatedAt = ParseDate(product.DateCreated),
            ExternalUpdatedAt = ParseDate(product.DateUpdated),
            Images = images
        };
    }

    private static DateTimeOffset? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        value = value.Trim();
        if (value.Length >= 5 && (value[^5] == '+' || value[^5] == '-') &&
            value[^4..].All(char.IsDigit))
            value = value.Insert(value.Length - 2, ":");
        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var result)
            ? result : null;
    }

    private static decimal? ParseVatPercent(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var vat) &&
            vat >= 0 && vat <= 100 ? decimal.Round(vat, 2) : null;
    }
}
