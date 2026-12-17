using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Domain.Exceptions;
using Modaxa.Infrastructure.Services;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class StoreDisconnectPolicyTests
{
    [Fact]
    public void NoJobs_CanDisconnect()
    {
        StoreDisconnectPolicy.EnsureSafe(Array.Empty<PublishJob>());
    }

    [Fact]
    public void OnlyQueuedJobs_CanDisconnect()
    {
        StoreDisconnectPolicy.EnsureSafe(new[]
        {
            new PublishJob { Status = PublishJobStatus.Queued }
        });
    }

    [Fact]
    public void ProcessingJob_PreventsDisconnect()
    {
        Assert.Throws<BusinessRuleException>(() =>
            StoreDisconnectPolicy.EnsureSafe(new[]
            {
                new PublishJob { Status = PublishJobStatus.Processing }
            }));
    }

    [Fact]
    public void RequiresReviewJob_PreventsDisconnect()
    {
        Assert.Throws<BusinessRuleException>(() =>
            StoreDisconnectPolicy.EnsureSafe(new[]
            {
                new PublishJob { Status = PublishJobStatus.RequiresReview }
            }));
    }

    [Fact]
    public void HistoricalCompletedJobs_DoNotBlockDisconnect()
    {
        StoreDisconnectPolicy.EnsureSafe(new[]
        {
            new PublishJob { Status = PublishJobStatus.Completed },
            new PublishJob { Status = PublishJobStatus.Rejected }
        });
    }
}
