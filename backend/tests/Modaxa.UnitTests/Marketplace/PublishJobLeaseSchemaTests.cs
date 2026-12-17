using Microsoft.EntityFrameworkCore;
using Modaxa.Domain.Entities;
using Modaxa.Infrastructure.Persistence;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class PublishJobLeaseSchemaTests
{
    private static AppDbContext Db()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(
                "Server=127.0.0.1;Database=NeverConnect;User Id=none;Password=none;TrustServerCertificate=True")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void LeaseTokenAndExpiry_ArePersisted()
    {
        using var db = Db();
        var entity = db.Model.FindEntityType(typeof(PublishJob));
        Assert.NotNull(entity);

        var leaseId = entity.FindProperty(nameof(PublishJob.LeaseId));
        var expiry = entity.FindProperty(nameof(PublishJob.LeaseExpiresAt));

        Assert.NotNull(leaseId);
        Assert.NotNull(expiry);
        Assert.True(leaseId.IsNullable);
        Assert.True(expiry.IsNullable);
    }

    [Fact]
    public void ExpiryQuery_HasCompositeIndex()
    {
        using var db = Db();
        var entity = db.Model.FindEntityType(typeof(PublishJob));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetIndexes(), index =>
            index.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "Status", "LeaseExpiresAt" }));
    }

    [Fact]
    public void LeaseClaims_RemainScopedToCorrectTenantListing()
    {
        using var db = Db();
        var entity = db.Model.FindEntityType(typeof(PublishJob));
        Assert.NotNull(entity);

        var foreignKey = Assert.Single(
            entity.GetForeignKeys(),
            x => x.PrincipalEntityType.ClrType == typeof(ProductListing));

        Assert.Equal(
            new[] { "WorkspaceId", "ProductListingId", "ProductId", "StoreId" },
            foreignKey.Properties.Select(x => x.Name).ToArray());
    }
}
