using Modaxa.Application.Services;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class PublishJobPolicyTests
{
    private static Product ValidProduct() => new()
    {
        Name = "Demo",
        Price = 100m,
        Stock = 5,
        Currency = "TRY",
        Images = new List<ProductImage>
        {
            new() { RemoteUrl = "https://example.com/1.jpg" }
        }
    };

    [Fact]
    public void NewProductAndNoJobs_CanQueue()
    {
        PublishJobPolicy.EnsureCanQueue(
            ValidProduct(), null, Array.Empty<PublishJob>());
    }

    [Fact]
    public void PublishedListing_CannotQueue()
    {
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobPolicy.EnsureCanQueue(
                ValidProduct(),
                new ProductListing { Status = ProductListingStatus.Published },
                Array.Empty<PublishJob>()));
    }

    [Fact]
    public void RequiresReviewListing_CannotQueue()
    {
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobPolicy.EnsureCanQueue(
                ValidProduct(),
                new ProductListing { Status = ProductListingStatus.RequiresReview },
                Array.Empty<PublishJob>()));
    }

    [Fact]
    public void ExistingQueuedJob_CannotQueue()
    {
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobPolicy.EnsureCanQueue(
                ValidProduct(),
                new ProductListing { Status = ProductListingStatus.Draft },
                new[] { new PublishJob { Status = PublishJobStatus.Queued } }));
    }

    [Fact]
    public void FailedListingWithRejectedHistory_CanQueue()
    {
        PublishJobPolicy.EnsureCanQueue(
            ValidProduct(),
            new ProductListing { Status = ProductListingStatus.Failed },
            new[] { new PublishJob { Status = PublishJobStatus.Rejected } });
    }

    [Fact]
    public void MissingImage_CannotQueue()
    {
        var product = ValidProduct();
        product.Images.Clear();
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobPolicy.EnsureCanQueue(
                product, null, Array.Empty<PublishJob>()));
    }

    [Fact]
    public void HttpImage_CannotQueue()
    {
        var product = ValidProduct();
        product.Images.First().RemoteUrl = "http://example.com/image.jpg";
        Assert.Throws<BusinessRuleException>(() =>
            PublishJobPolicy.EnsureCanQueue(
                product, null, Array.Empty<PublishJob>()));
    }
}
