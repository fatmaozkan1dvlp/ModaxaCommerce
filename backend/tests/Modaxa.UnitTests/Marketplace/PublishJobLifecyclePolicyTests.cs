using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Application.Services;
using Modaxa.Domain.Enums;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class PublishJobLifecyclePolicyTests
{
    [Fact]
    public void VerifiedRemoteCreate_CompletesListing()
    {
        var resolution = PublishJobLifecyclePolicy.Resolve(new MarketplacePublishResultDto
        {
            Outcome = MarketplacePublishOutcome.Published,
            ExternalProductId = "remote-42",
            ExternalProductUrl = "https://example.test/p/42"
        });

        Assert.Equal(PublishJobStatus.Completed, resolution.JobStatus);
        Assert.Equal(ProductListingStatus.Published, resolution.ListingStatus);
        Assert.Equal("remote-42", resolution.RemoteProductId);
    }

    [Fact]
    public void PublishedWithoutExternalId_RequiresReview()
    {
        var result = PublishJobLifecyclePolicy.Resolve(
            new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Published
            });

        Assert.Equal(PublishJobStatus.RequiresReview, result.JobStatus);
        Assert.Null(result.RemoteProductId);
    }

    [Theory]
    [InlineData(MarketplacePublishOutcome.Accepted)]
    [InlineData(MarketplacePublishOutcome.RequiresReview)]
    public void AmbiguousOutcomes_AreQuarantined(MarketplacePublishOutcome outcome)
    {
        var resolution = PublishJobLifecyclePolicy.Resolve(
            new MarketplacePublishResultDto { Outcome = outcome });

        Assert.Equal(PublishJobStatus.RequiresReview, resolution.JobStatus);
        Assert.Equal(ProductListingStatus.RequiresReview, resolution.ListingStatus);
    }

    [Fact]
    public void ExplicitRejection_IsRecordedWithoutAutoRetry()
    {
        var resolution = PublishJobLifecyclePolicy.Resolve(
            new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Rejected,
                Message = "Validation failed."
            });

        Assert.Equal(PublishJobStatus.Rejected, resolution.JobStatus);
        Assert.Equal(ProductListingStatus.Failed, resolution.ListingStatus);
        Assert.Equal("REMOTE_REJECTED", resolution.ErrorCode);
    }

    [Fact]
    public void OversizedExternalId_IsNotTrusted()
    {
        var resolution = PublishJobLifecyclePolicy.Resolve(
            new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Published,
                ExternalProductId = new string('a', 151)
            });

        Assert.Equal(PublishJobStatus.RequiresReview, resolution.JobStatus);
    }
}
