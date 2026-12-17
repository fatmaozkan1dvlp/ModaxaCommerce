using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;

namespace Modaxa.Infrastructure.Persistence.Configurations;

public sealed class StoreOAuthAttemptConfiguration
    : IEntityTypeConfiguration<StoreOAuthAttempt>
{
    public void Configure(EntityTypeBuilder<StoreOAuthAttempt> builder)
    {
        builder.ToTable("StoreOAuthAttempts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.WorkspaceId).IsRequired();
        builder.Property(x => x.StoreId).IsRequired();
        builder.Property(x => x.UserId).IsRequired();
        builder.Property(x => x.Provider).HasConversion<int>().IsRequired();
        builder.Property(x => x.StateHash).IsRequired().HasMaxLength(64);
        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.Store)
            .WithMany()
            .HasForeignKey(x => new { x.WorkspaceId, x.StoreId })
            .HasPrincipalKey(x => new { x.WorkspaceId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.StateHash).IsUnique();
        builder.HasIndex(x => x.ExpiresAt);
        builder.HasIndex(x => new { x.WorkspaceId, x.StoreId, x.CreatedAt });
    }
}
