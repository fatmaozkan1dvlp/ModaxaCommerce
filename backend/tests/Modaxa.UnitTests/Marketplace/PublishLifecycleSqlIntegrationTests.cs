using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Modaxa.Application.DTOs.Marketplace;
using Modaxa.Domain.Entities;
using Modaxa.Domain.Enums;
using Modaxa.Infrastructure.Persistence;
using Modaxa.Infrastructure.Services;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

/// <summary>
/// Opt-in SQL Server integration tests. Each run creates and destroys its own
/// randomly named database. Never point this test at an existing app DB.
/// </summary>
public sealed class PublishLifecycleSqlIntegrationTests
{
    [Fact]
    public async Task TwoWorkers_CannotClaimSameJob_AndExpiredJobNeedsReview()
    {
        var cs = Environment.GetEnvironmentVariable("MODAXA_TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            Assert.Skip("Set MODAXA_TEST_SQLSERVER_CONNECTION to an isolated SQL Server test instance.");
            return;
        }

        var databaseName = "ModaxaLifecycleTest_" + Guid.NewGuid().ToString("N");
        var builder = new SqlConnectionStringBuilder(cs)
        {
            InitialCatalog = databaseName,
            Pooling = false
        };
        var testConnectionString = builder.ConnectionString;

        // Generate DB name ourselves; never use or drop any database named
        // in the environment variable.
        try
        {
            await using (var db = NewDb(testConnectionString))
            {
                await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
            }

            Guid jobId;
            await using (var db = NewDb(testConnectionString))
            {
                var workspace = new Workspace
                {
                    Name = "Isolated SQL Test",
                    Slug = "test-" + Guid.NewGuid().ToString("N")
                };
                var store = new Store
                {
                    WorkspaceId = workspace.Id,
                    Workspace = workspace,
                    Provider = MarketplaceProvider.Shopier,
                    Name = "Fake Store",
                    Status = StoreStatus.Connected,
                    IsActive = true
                };
                var product = new Product
                {
                    WorkspaceId = workspace.Id,
                    Workspace = workspace,
                    Name = "Fake Product",
                    Description = "Never sent remotely",
                    Currency = "TRY",
                    Price = 79.90m,
                    Stock = 5
                };
                var listing = new ProductListing
                {
                    WorkspaceId = workspace.Id,
                    ProductId = product.Id,
                    StoreId = store.Id,
                    Product = product,
                    Store = store,
                    Status = ProductListingStatus.Pending
                };
                var job = new PublishJob
                {
                    WorkspaceId = workspace.Id,
                    ProductId = product.Id,
                    StoreId = store.Id,
                    ProductListingId = listing.Id,
                    Listing = listing,
                    ClientRequestId = Guid.NewGuid(),
                    RequestedByUserId = Guid.NewGuid(),
                    Status = PublishJobStatus.Queued
                };
                db.PublishJobs.Add(job);
                await db.SaveChangesAsync(TestContext.Current.CancellationToken);
                jobId = job.Id;
            }

            async Task<Modaxa.Application.Interfaces.Services.PublishJobClaim?> Claim()
            {
                await using var workerDb = NewDb(testConnectionString);
                return await new PublishJobLifecycleService(workerDb)
                    .TryClaimNextAsync(TestContext.Current.CancellationToken);
            }

            var claims = await Task.WhenAll(Claim(), Claim());
            Assert.Single(claims, c => c is not null);
            var claimed = Assert.Single(claims.Where(x => x is not null));
            Assert.Equal(jobId, claimed!.JobId);

            await using (var expireDb = NewDb(testConnectionString))
            {
                await expireDb.PublishJobs.Where(x => x.Id == jobId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.LeaseExpiresAt,
                            DateTimeOffset.UtcNow.AddMinutes(-1)),
                        TestContext.Current.CancellationToken);
            }

            await using (var recoveryDb = NewDb(testConnectionString))
            {
                var recovered = await new PublishJobLifecycleService(recoveryDb)
                    .QuarantineExpiredClaimsAsync(
                        cancellationToken: TestContext.Current.CancellationToken);
                Assert.Equal(1, recovered);
            }

            await using (var checkDb = NewDb(testConnectionString))
            {
                var job = await checkDb.PublishJobs.SingleAsync(
                    x => x.Id == jobId, TestContext.Current.CancellationToken);
                var listing = await checkDb.ProductListings.SingleAsync(
                    x => x.Id == job.ProductListingId, TestContext.Current.CancellationToken);

                Assert.Equal(PublishJobStatus.RequiresReview, job.Status);
                Assert.Equal(ProductListingStatus.RequiresReview, listing.Status);
                Assert.Equal(1, job.AttemptCount);
                Assert.Null(job.RemoteProductId);
            }

            Assert.Null(await Claim());
        }
        finally
        {
            // Drop only our brand-new, GUID-suffixed test DB.
            // If migration failed, EnsureDeleted is still safe for this name.
            await using var cleanupDb = NewDb(testConnectionString);
            await cleanupDb.Database.EnsureDeletedAsync(CancellationToken.None);
        }
    }

    private static AppDbContext NewDb(string connectionString)
    {
        return new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options);
    }
}
