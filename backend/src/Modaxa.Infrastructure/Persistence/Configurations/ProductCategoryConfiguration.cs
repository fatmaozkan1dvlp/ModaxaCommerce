using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class ProductCategoryConfiguration
    : IEntityTypeConfiguration<ProductCategory>
    {
        public void Configure(
        EntityTypeBuilder<ProductCategory> builder)
        {
            builder.ToTable("ProductCategories");

            builder.HasKey(x => new
            {
                x.ProductId,
                x.CategoryId
            });

            builder.Property(x => x.WorkspaceId)
                .IsRequired();

            builder.HasOne(x => x.Product)
                .WithMany(x => x.ProductCategories)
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
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.Category)
                .WithMany(x => x.ProductCategories)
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
        }
    }
}
