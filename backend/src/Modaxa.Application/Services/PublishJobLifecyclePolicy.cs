using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Enums;

namespace Modaxa.Application.Services;

/// <summary>
/// Fail-closed mapping from a remote result to persisted job/listing states.
/// This policy cannot initiate any remote operation.
/// </summary>
public static class PublishJobLifecyclePolicy
{
    public static PublishJobResolution Resolve(MarketplacePublishResultDto result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Outcome == MarketplacePublishOutcome.Published &&
            !string.IsNullOrWhiteSpace(result.ExternalProductId) &&
            result.ExternalProductId.Length <= 150 &&
            (string.IsNullOrWhiteSpace(result.ExternalProductUrl) ||
                (result.ExternalProductUrl.Length <= 2048 &&
                 Uri.TryCreate(result.ExternalProductUrl, UriKind.Absolute,
                     out var uri) &&
                 uri.Scheme == Uri.UriSchemeHttps &&
                 string.IsNullOrWhiteSpace(uri.UserInfo))))
        {
            return new PublishJobResolution(
                PublishJobStatus.Completed,
                ProductListingStatus.Published,
                result.ExternalProductId,
                result.ExternalProductUrl,
                null,
                null);
        }

        // An explicit remote validation rejection can be recorded as failed,
        // but no automatic replay is performed even after such a rejection.
        if (result.Outcome == MarketplacePublishOutcome.Rejected)
        {
            return new PublishJobResolution(
                PublishJobStatus.Rejected,
                ProductListingStatus.Failed,
                null, null,
                "REMOTE_REJECTED",
                Truncate(result.Message ?? "Remote creation rejected."));
        }

        // Accepted, unknown outcomes, malformed success, connection drops,
        // and unrecognized future status values are all ambiguous.
        return new PublishJobResolution(
            PublishJobStatus.RequiresReview,
            ProductListingStatus.RequiresReview,
            null, null,
            "OUTCOME_UNVERIFIED",
            "Remote creation may have succeeded. Verify before any new attempt.");
    }

    private static string Truncate(string value) =>
        value.Length <= 2000 ? value : value[..2000];
}

public sealed record PublishJobResolution(
    PublishJobStatus JobStatus,
    ProductListingStatus ListingStatus,
    string? RemoteProductId,
    string? RemoteProductUrl,
    string? ErrorCode,
    string? ErrorMessage);
