using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Application.DTOs.Marketplace
{
    public class MarketplacePublishResultDto
    {
        public MarketplacePublishOutcome Outcome { get; set; }
            = MarketplacePublishOutcome.RequiresReview;

        public string? ExternalProductId { get; set; }

        public string? ExternalProductUrl { get; set; }

        public string? ExternalOperationId { get; set; }

        public string? ErrorCode { get; set; }

        public string? Message { get; set; }

        public MarketplaceProductDto? Product { get; set; }

        public bool Success =>
            Outcome == MarketplacePublishOutcome.Published;

        public bool RequiresReview =>
            Outcome == MarketplacePublishOutcome.RequiresReview;
    }
}
