using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modaxa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Infrastructure.Persistence.Configurations
{
    public class StoreCredentialConfiguration
    : IEntityTypeConfiguration<StoreCredential>
    {
        public void Configure(
            EntityTypeBuilder<StoreCredential> builder)
        {
            builder.ToTable("StoreCredentials");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.WorkspaceId)
                .IsRequired();

            builder.Property(x => x.StoreId)
                .IsRequired();

            builder.Property(x => x.EncryptedAccessToken)
                .IsRequired()
                .HasColumnType("nvarchar(max)");

            builder.Property(x => x.EncryptedRefreshToken)
                .HasColumnType("nvarchar(max)");

            builder.Property(x => x.Scope)
                .HasMaxLength(2000);

            builder.Property(x => x.TokenType)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(x => x.RowVersion)
                .IsRowVersion();

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            builder.HasOne(x => x.Store)
                .WithOne(x => x.Credential)
                .HasForeignKey<StoreCredential>(x => new
                {
                    x.WorkspaceId,
                    x.StoreId
                })
                .HasPrincipalKey<Store>(x => new
                {
                    x.WorkspaceId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.WorkspaceId,
                x.StoreId
            })
            .IsUnique();
        }
    }
}
