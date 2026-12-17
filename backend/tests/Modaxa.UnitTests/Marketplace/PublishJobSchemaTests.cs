using Microsoft.EntityFrameworkCore;
using Modaxa.Domain.Entities;
using Modaxa.Infrastructure.Persistence;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class PublishJobSchemaTests
{
    private static AppDbContext CreateContext()
    {
        // Model-only checks. No connection or database is opened.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(
                "Server=127.0.0.1;Database=NeverConnect;User Id=none;Password=none;TrustServerCertificate=True")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public void JobCompositeForeignKey_PreventsCrossTenantOrStoreLinkage()
    {
        using var db = CreateContext();

        var entity = db.Model.FindEntityType(typeof(PublishJob));
        Assert.NotNull(entity);

        var relationship = Assert.Single(
            entity.GetForeignKeys().Where(x =>
                x.PrincipalEntityType.ClrType == typeof(ProductListing)));

        Assert.Equal(
            new[] { "WorkspaceId", "ProductListingId", "ProductId", "StoreId" },
            relationship.Properties.Select(x => x.Name).ToArray());

        Assert.Equal(
            new[] { "WorkspaceId", "Id", "ProductId", "StoreId" },
            relationship.PrincipalKey.Properties.Select(x => x.Name).ToArray());
    }

    [Fact]
    public void ClientRequestId_HasUniqueStoreScopedIndex()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(PublishJob));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "WorkspaceId", "StoreId", "ClientRequestId" }));
    }

    [Fact]
    public void OutstandingJobs_HaveUniqueListingIndex()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(PublishJob));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "WorkspaceId", "ProductListingId" }));
    }

    [Fact]
    public void DurableJobs_AreRegisteredAsEfEntities()
    {
        using var db = CreateContext();
        Assert.NotNull(db.Model.FindEntityType(typeof(PublishJob)));
        Assert.NotNull(db.Model.FindEntityType(typeof(ProductListing)));
        Assert.NotNull(db.Model.FindEntityType(typeof(Store)));
    }
}
