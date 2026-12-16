using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration
    : IEntityTypeConfiguration<Product>
    {
        public void Configure(
        EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.HasKey(x => x.Id);

            builder.HasAlternateKey(x => new
            {
                x.WorkspaceId,
                x.Id
            });

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(x => x.Description)
                .IsRequired();

            builder.Property(x => x.SKU)
                .HasMaxLength(100);

            builder.Property(x => x.Price)
                .HasPrecision(18, 2);

            builder.Property(x => x.DiscountedPrice)
                .HasPrecision(18, 2);

            builder.Property(x => x.ShippingPrice)
                .HasPrecision(18, 2);

            builder.Property(x => x.VatPercent)
                .HasPrecision(5, 2);

            builder.Property(x => x.Currency)
                .IsRequired()
                .HasMaxLength(3);

            builder.Property(x => x.Status)
                .HasConversion<int>();

            builder.Property(x => x.ShopierProductId)
                .HasMaxLength(100);

            builder.Property(x => x.ShopierUrl)
                .HasMaxLength(2048);

            builder.Property(x => x.ProductType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.ShopierStockStatus)
                .HasMaxLength(50);

            builder.Property(x => x.ShippingPayer)
                .HasMaxLength(50);

            builder.Property(x => x.WorkspaceId)
                .IsRequired();

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.ShopierProductId
            })
                .IsUnique()
                .HasFilter("[ShopierProductId] IS NOT NULL");

            builder.HasIndex(x => x.SKU);

            builder.HasIndex(x => x.Status);

            builder.HasOne(x => x.Category)
                .WithMany(x => x.Products)
                .HasForeignKey(x => new
                {
                    x.WorkspaceId,
                    x.CategoryId
                })
                .HasPrincipalKey(x => new
                {
                    x.WorkspaceId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasMany(x => x.Images)
                .WithOne(x => x.Product)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Workspace)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.Status
            });

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.SKU
            });
        }
    }
}
