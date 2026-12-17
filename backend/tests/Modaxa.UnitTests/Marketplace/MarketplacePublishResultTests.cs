using Modaxa.Application.DTOs.Marketplace;
using Xunit;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.UnitTests.Marketplace
{
    public sealed class MarketplacePublishResultTests
    {
        [Fact]
        public void Published_ShouldBeSuccessful()
        {
            var result = new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Published,
                ExternalProductId = "test-123"
            };

            Assert.True(result.Success);
            Assert.False(result.RequiresReview);
        }

        [Fact]
        public void Rejected_ShouldNotBeSuccessful()
        {
            var result = new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Rejected,
                ErrorCode = "VALIDATION_ERROR",
                Message = "Invalid product."
            };

            Assert.False(result.Success);
            Assert.False(result.RequiresReview);
        }

        [Fact]
        public void UnknownOutcome_ShouldRequireReview()
        {
            var result = new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.RequiresReview,
                ErrorCode = "PUBLISH_OUTCOME_UNKNOWN"
            };

            Assert.False(result.Success);
            Assert.True(result.RequiresReview);
        }

        [Fact]
        public void Accepted_ShouldNotBeMarkedAsPublished()
        {
            var result = new MarketplacePublishResultDto
            {
                Outcome = MarketplacePublishOutcome.Accepted,
                ExternalOperationId = "operation-123"
            };

            Assert.False(result.Success);
            Assert.False(result.RequiresReview);
        }

        [Fact]
        public void DefaultResult_ShouldRequireReview()
        {
            var result = new MarketplacePublishResultDto();

            Assert.Equal(
                MarketplacePublishOutcome.RequiresReview,
                result.Outcome);

            Assert.False(result.Success);
            Assert.True(result.RequiresReview);
        }
    }
}
