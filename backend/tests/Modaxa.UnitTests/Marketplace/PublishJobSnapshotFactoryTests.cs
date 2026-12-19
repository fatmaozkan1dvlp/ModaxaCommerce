using Modaxa.Application.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Exceptions;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class PublishJobSnapshotFactoryTests
{
    private static Product Product() => new()
    {
        Name = "Original Product",
        Description = "Original Description",
        Price = 99.90m,
        Currency = "TRY",
        Stock = 6,
        Images = new List<ProductImage>
        {
            new() { RemoteUrl = "https://example.test/front.jpg", IsMainImage = true, DisplayOrder = 1 },
            new() { RemoteUrl = "https://example.test/back.jpg", DisplayOrder = 2 }
        }
    };

    [Fact]
    public void Snapshot_BindsListingAndSurvivesProductEditing()
    {
        var product = Product();
        var listing = new ProductListing
        {
            TitleOverride = "Store-specific Title",
            PriceOverride = 124.50m,
            StockOverride = 3
        };

        var snapshot = PublishJobSnapshotFactory.Capture(product, listing);
        product.Name = "Changed Later";
        product.Price = 500;
        product.Images.First().RemoteUrl = "https://example.test/new.jpg";

        var loaded = PublishJobSnapshotFactory.VerifyAndRead(snapshot.Json, snapshot.Sha256);

        Assert.Equal(product.Id, loaded.ProductId);
        Assert.Equal(listing.Id, loaded.ListingId);
        Assert.Equal("Store-specific Title", loaded.Title);
        Assert.Equal(124.50m, loaded.Price);
        Assert.Equal(3, loaded.Stock);
        Assert.Equal("https://example.test/front.jpg", loaded.Images.First().Url);
    }

    [Fact]
    public void RepeatCapture_IsDeterministic()
    {
        var product = Product();
        var listing = new ProductListing();

        var a = PublishJobSnapshotFactory.Capture(product, listing);
        var b = PublishJobSnapshotFactory.Capture(product, listing);

        Assert.Equal(a.Json, b.Json);
        Assert.Equal(a.Sha256, b.Sha256);
        Assert.Equal(64, a.Sha256.Length);
    }

    [Fact]
    public void ChangedJson_IsRejected()
    {
        var snapshot = PublishJobSnapshotFactory.Capture(Product(), new ProductListing());
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobSnapshotFactory.VerifyAndRead(
                snapshot.Json.Replace("Original Product", "Tampered Product"),
                snapshot.Sha256));
    }

    [Fact]
    public void SnapshotFromDifferentListing_IsRejected()
    {
        var product = Product();
        var listing = new ProductListing();
        var snapshot = PublishJobSnapshotFactory.Capture(product, listing);
        var job = new PublishJob
        {
            ProductId = product.Id,
            ProductListingId = Guid.NewGuid(),
            RequestSnapshotJson = snapshot.Json,
            RequestSnapshotHash = snapshot.Sha256
        };

        Assert.Throws<BusinessRuleException>(() =>
            PublishJobSnapshotFactory.VerifyForJob(job));
    }

    [Fact]
    public void SnapshotForMatchingJob_CanBeRead()
    {
        var product = Product();
        var listing = new ProductListing();
        var snapshot = PublishJobSnapshotFactory.Capture(product, listing);
        var job = new PublishJob
        {
            ProductId = product.Id,
            ProductListingId = listing.Id,
            RequestSnapshotJson = snapshot.Json,
            RequestSnapshotHash = snapshot.Sha256
        };

        var request = PublishJobSnapshotFactory.VerifyForJob(job);
        Assert.Equal(product.Id, request.ProductId);
        Assert.Equal(listing.Id, request.ListingId);
    }

    [Fact]
    public void MissingSnapshot_IsRejected()
    {
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobSnapshotFactory.VerifyAndRead("", ""));
    }
}
