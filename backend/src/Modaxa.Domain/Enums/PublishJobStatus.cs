namespace Modaxa.Domain.Enums;

/// <summary>
/// External create operations are intentionally never retried automatically
/// after their outcome becomes uncertain.
/// </summary>
public enum PublishJobStatus
{
    Queued = 0,
    Processing = 1,
    Completed = 2,
    Rejected = 3,
    RequiresReview = 4,
    Cancelled = 5
}
