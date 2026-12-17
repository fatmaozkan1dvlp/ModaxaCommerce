using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class StoreConfiguration : IEntityTypeConfiguration<Store>
    {
        public void Configure(EntityTypeBuilder<Store> builder)
        {
            builder.ToTable("Stores");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.WorkspaceId)
                .IsRequired();

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.Provider)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.ExternalStoreId)
                .HasMaxLength(150);

            builder.Property(x => x.StoreUrl)
                .HasMaxLength(2048);

            builder.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.IsActive)
                .IsRequired();

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            builder.HasOne(x => x.Workspace)
                .WithMany(x => x.Stores)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasAlternateKey(x => new
            {
                x.WorkspaceId,
                x.Id
            });

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.Provider,
                x.ExternalStoreId
            })
            .IsUnique()
            .HasFilter("[ExternalStoreId] IS NOT NULL");

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.IsActive
            });

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.Status
            });
        }
    }
}
