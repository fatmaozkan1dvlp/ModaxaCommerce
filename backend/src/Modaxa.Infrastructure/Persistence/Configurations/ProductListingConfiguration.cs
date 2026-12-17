using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class ProductListingConfiguration
    : IEntityTypeConfiguration<ProductListing>
    {
        public void Configure(
            EntityTypeBuilder<ProductListing> builder)
        {
            builder.ToTable("ProductListings", table =>
            {
                table.HasCheckConstraint(
                    "CK_ProductListings_PriceOverride",
                    "[PriceOverride] IS NULL OR [PriceOverride] > 0");

                table.HasCheckConstraint(
                    "CK_ProductListings_StockOverride",
                    "[StockOverride] IS NULL OR [StockOverride] >= 0");

                table.HasCheckConstraint(
                    "CK_ProductListings_Status",
                    "[Status] IN (0, 1, 2, 3, 4, 5, 6)");
            });

            builder.HasKey(x => x.Id);

            builder.Property(x => x.WorkspaceId)
                .IsRequired();

            builder.Property(x => x.ProductId)
                .IsRequired();

            builder.Property(x => x.StoreId)
                .IsRequired();

            builder.Property(x => x.ExternalProductId)
                .HasMaxLength(150);

            builder.Property(x => x.ExternalProductUrl)
                .HasMaxLength(2048);

            builder.Property(x => x.TitleOverride)
                .HasMaxLength(250);

            builder.Property(x => x.DescriptionOverride)
                .HasColumnType("nvarchar(max)");

            builder.Property(x => x.PriceOverride)
                .HasPrecision(18, 2);

            builder.Property(x => x.CurrencyOverride)
                .HasMaxLength(3);

            builder.Property(x => x.Status)
                .HasConversion<int>()
                .IsRequired();

            builder.Property(x => x.LastPublishError)
                .HasMaxLength(2000);

            builder.Property(x => x.RowVersion)
                .IsRowVersion();

            builder.HasAlternateKey(x => new
            {
                x.WorkspaceId,
                x.Id
            });

            // Composite key allows publish jobs to prove tenant, store and
            // product belong to the very same listing.
            builder.HasAlternateKey(x => new
            {
                x.WorkspaceId,
                x.Id,
                x.ProductId,
                x.StoreId
            });

            builder.HasOne(x => x.Product)
                .WithMany(x => x.Listings)
                .HasForeignKey(x => new
                {
                    x.WorkspaceId,
                    x.ProductId
                })
                .HasPrincipalKey(x => new
                {
                    x.WorkspaceId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Store)
                .WithMany(x => x.Listings)
                .HasForeignKey(x => new
                {
                    x.WorkspaceId,
                    x.StoreId
                })
                .HasPrincipalKey(x => new
                {
                    x.WorkspaceId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.ProductId,
                x.StoreId
            })
            .IsUnique();

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.StoreId,
                x.ExternalProductId
            })
            .IsUnique()
            .HasFilter("[ExternalProductId] IS NOT NULL");

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.StoreId,
                x.Status
            });
        }
    }
}
