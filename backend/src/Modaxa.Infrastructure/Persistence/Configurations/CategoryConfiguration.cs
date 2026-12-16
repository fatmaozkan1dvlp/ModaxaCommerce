using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class CategoryConfiguration
    : IEntityTypeConfiguration<Category>
    {
        public void Configure(
       EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");

            builder.HasKey(x => x.Id);

            builder.HasAlternateKey(x => new
            {
                x.WorkspaceId,
                x.Id
            });

            builder.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.ShopierCategoryId)
                .HasMaxLength(100);

            builder.Property(x => x.WorkspaceId)
                .IsRequired();

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.ShopierCategoryId
            })
                .IsUnique()
                .HasFilter("[ShopierCategoryId] IS NOT NULL");

            builder.HasOne(x => x.Workspace)
                .WithMany(x => x.Categories)
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.Name
            });
        }
    }
}
