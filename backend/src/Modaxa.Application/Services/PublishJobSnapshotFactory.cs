using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Application.Services;

/// <summary>
/// Captures a versioned, deterministic, immutable request payload at queue time.
/// The serialized payload is the source of truth for a future worker.
/// </summary>
public static class PublishJobSnapshotFactory
{
    private static readonly JsonSerializerOptions Options =
        new(JsonSerializerDefaults.Web);

    public static PublishJobSnapshot Capture(Product product, ProductListing? listing)
    {
        ArgumentNullException.ThrowIfNull(product);

        var imageRows = product.Images
            .OrderByDescending(x => x.IsMainImage)
            .ThenBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .ToArray();

        if (imageRows.Length == 0 || imageRows.Any(x =>
            string.IsNullOrWhiteSpace(x.RemoteUrl) ||
            !Uri.TryCreate(x.RemoteUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo)))
        {
            throw new BusinessRuleException("Snapshot requires valid HTTPS images.");
        }

        var item = new MarketplaceCreateProductDto
        {
            ProductId = product.Id,
            ListingId = listing?.Id ?? Guid.Empty,
            Title = (listing?.TitleOverride ?? product.Name).Trim(),
            Description = listing?.DescriptionOverride ?? product.Description,
            SKU = product.SKU,
            Price = listing?.PriceOverride ?? product.Price,
            Stock = listing?.StockOverride ?? product.Stock,
            Currency = listing?.CurrencyOverride ?? product.Currency,
            ProductType = product.ProductType,
            Images = imageRows.Select((x, index) => new MarketplaceImageDto
            {
                Url = x.RemoteUrl!,
                Placement = index + 1,
                IsMainImage = index == 0
            }).ToList()
        };

        // When no listing exists yet, the ID is attached below after creating
        // the listing; caller must supply its generated ID for correct binding.
        if (item.ListingId == Guid.Empty)
            throw new BusinessRuleException("Listing identity must be allocated before snapshot.");

        if (string.IsNullOrWhiteSpace(item.Title) ||
            item.Title.Length > 250 ||
            item.Price <= 0 ||
            item.Stock < 0 ||
            string.IsNullOrWhiteSpace(item.Currency) ||
            item.Currency.Length != 3)
        {
            throw new BusinessRuleException("Invalid product snapshot.");
        }

        var envelope = new PublishRequestSnapshotV1(1, item);
        var json = JsonSerializer.Serialize(envelope, Options);
        var hash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(json)));

        return new PublishJobSnapshot(json, hash);
    }

    /// <summary>
    /// Every worker must check that an intact snapshot belongs to the claimed
    /// job; neither another listing nor another product may be substituted.
    /// </summary>
    public static MarketplaceCreateProductDto VerifyForJob(PublishJob job)
    {
        ArgumentNullException.ThrowIfNull(job);
        var product = VerifyAndRead(
            job.RequestSnapshotJson ?? "",
            job.RequestSnapshotHash ?? "");

        if (product.ProductId != job.ProductId ||
            product.ListingId != job.ProductListingId ||
            job.ProductId == Guid.Empty ||
            job.ProductListingId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "Publishing snapshot does not belong to this job.");
        }

        return product;
    }

    public static MarketplaceCreateProductDto VerifyAndRead(
        string json, string sha256)
    {
        if (string.IsNullOrWhiteSpace(json) ||
            string.IsNullOrWhiteSpace(sha256) ||
            sha256.Length != 64)
        {
            throw new BusinessRuleException("Publishing snapshot is missing.");
        }

        var calculated = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        byte[] expected;
        try
        {
            expected = Convert.FromHexString(sha256);
        }
        catch (FormatException)
        {
            throw new BusinessRuleException("Publishing snapshot hash is invalid.");
        }

        if (expected.Length != calculated.Length ||
            !CryptographicOperations.FixedTimeEquals(calculated, expected))
        {
            throw new BusinessRuleException("Publishing snapshot has changed.");
        }

        try
        {
            var snapshot = JsonSerializer.Deserialize<PublishRequestSnapshotV1>(
                json, Options);

            if (snapshot is null ||
                snapshot.Version != 1 ||
                snapshot.Product is null ||
                snapshot.Product.ProductId == Guid.Empty ||
                snapshot.Product.ListingId == Guid.Empty)
            {
                throw new BusinessRuleException("Unsupported publishing snapshot.");
            }

            return snapshot.Product;
        }
        catch (JsonException)
        {
            throw new BusinessRuleException("Publishing snapshot is invalid.");
        }
    }
}

public sealed record PublishJobSnapshot(string Json, string Sha256);

public sealed record PublishRequestSnapshotV1(
    int Version,
    MarketplaceCreateProductDto Product);
