using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class ProductImageConfiguration
    : IEntityTypeConfiguration<ProductImage>
    {
        public void Configure(
            EntityTypeBuilder<ProductImage> builder)
        {
            builder.ToTable("ProductImages");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.FileName)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.FilePath)
                .HasMaxLength(2048)
                .IsRequired(false);

            builder.Property(x => x.RemoteUrl)
                .HasMaxLength(2048);

            builder.Property(x => x.ShopierMediaId)
                .HasMaxLength(100);

            builder.HasIndex(x => new
            {
                x.ProductId,
                x.DisplayOrder
            });

            builder.HasIndex(x => new
            {
                x.ProductId,
                x.ShopierMediaId
            })
            .IsUnique()
            .HasFilter("[ShopierMediaId] IS NOT NULL");

            builder.HasIndex(x => x.ProductId)
                .IsUnique()
                .HasFilter("[IsMainImage] = 1");
        }
    }
}
