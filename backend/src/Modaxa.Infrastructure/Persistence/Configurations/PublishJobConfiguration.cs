using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;

namespace Modaxa.Infrastructure.Persistence.Configurations;

public sealed class PublishJobConfiguration : IEntityTypeConfiguration<PublishJob>
{
    public void Configure(EntityTypeBuilder<PublishJob> builder)
    {
        builder.ToTable("PublishJobs", table =>
        {
            table.HasCheckConstraint(
                "CK_PublishJobs_Status", "[Status] IN (0, 1, 2, 3, 4, 5)");
            table.HasCheckConstraint(
                "CK_PublishJobs_Attempts", "[AttemptCount] >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.HasAlternateKey(x => new { x.WorkspaceId, x.Id });

        builder.Property(x => x.WorkspaceId).IsRequired();
        builder.Property(x => x.StoreId).IsRequired();
        builder.Property(x => x.ProductId).IsRequired();
        builder.Property(x => x.ProductListingId).IsRequired();
        builder.Property(x => x.ClientRequestId).IsRequired();
        builder.Property(x => x.RequestedByUserId).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.AttemptCount).IsRequired();
        builder.Property(x => x.LeaseId);
        builder.Property(x => x.LeaseExpiresAt);
        builder.Property(x => x.RequestSnapshotJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.RequestSnapshotHash).HasMaxLength(64);
        builder.Property(x => x.RemoteOperationId).HasMaxLength(150);
        builder.Property(x => x.RemoteProductId).HasMaxLength(150);
        builder.Property(x => x.LastErrorCode).HasMaxLength(100);
        builder.Property(x => x.LastErrorMessage).HasMaxLength(2000);
        builder.Property(x => x.RowVersion).IsRowVersion();

        // Composite FK prevents linking a job to a listing from another tenant.
        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => new
            {
                x.WorkspaceId, x.ProductListingId, x.ProductId, x.StoreId
            })
            .HasPrincipalKey(x => new
            {
                x.WorkspaceId, x.Id, x.ProductId, x.StoreId
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.WorkspaceId, x.StoreId, x.ClientRequestId
        }).IsUnique();

        // Only one unfinished/unresolved create per listing, including
        // across multiple API processes. Rejected/cancelled/completed
        // historical operations do not occupy this index.
        builder.HasIndex(x => new
        {
            x.WorkspaceId, x.ProductListingId
        })
        .IsUnique()
        .HasFilter("[Status] IN (0, 1, 4)");

        builder.HasIndex(x => new
        {
            x.Status, x.CreatedAt
        });

        builder.HasIndex(x => new
        {
            x.Status, x.LeaseExpiresAt
        });

        builder.HasIndex(x => new
        {
            x.WorkspaceId, x.StoreId, x.Status, x.CreatedAt
        });
    }
}
