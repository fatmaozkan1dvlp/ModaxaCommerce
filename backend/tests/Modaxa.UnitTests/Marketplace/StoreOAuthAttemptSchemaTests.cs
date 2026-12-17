using Microsoft.EntityFrameworkCore;
using Modaxa.Domain.Entities;
using Modaxa.Infrastructure.Persistence;
using Xunit;

namespace Modaxa.UnitTests.Marketplace;

public sealed class StoreOAuthAttemptSchemaTests
{
    private static AppDbContext Db()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=NeverConnect;User Id=none;Password=none;TrustServerCertificate=True")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void StateHash_MustBeUnique()
    {
        using var db = Db();
        var entity = db.Model.FindEntityType(typeof(StoreOAuthAttempt));
        Assert.NotNull(entity);

        Assert.Contains(entity.GetIndexes(), x =>
            x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(
                new[] { "StateHash" }));
    }

    [Fact]
    public void OAuthAttempt_IsBoundToTheSameWorkspaceAndStore()
    {
        using var db = Db();
        var entity = db.Model.FindEntityType(typeof(StoreOAuthAttempt));
        Assert.NotNull(entity);

        var fk = Assert.Single(
            entity.GetForeignKeys(),
            f => f.PrincipalEntityType.ClrType == typeof(Store));

        Assert.Equal(
            new[] { "WorkspaceId", "StoreId" },
            fk.Properties.Select(x => x.Name).ToArray());

        Assert.Equal(
            new[] { "WorkspaceId", "Id" },
            fk.PrincipalKey.Properties.Select(x => x.Name).ToArray());
    }
}
