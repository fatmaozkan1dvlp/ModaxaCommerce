using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Infrastructure.Services;

/// <summary>
/// A store with ambiguous remote create operations must retain credentials
/// until its operations can be reconciled. Queued jobs have not been sent.
/// </summary>
public static class StoreDisconnectPolicy
{
    public static void EnsureSafe(IReadOnlyCollection<PublishJob> jobs)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        if (jobs.Any(x => x.Status is
                PublishJobStatus.Processing or PublishJobStatus.RequiresReview))
        {
            throw new BusinessRuleException(
                "Reconcile unresolved or in-flight publishing jobs before disconnecting.");
        }
    }
}
