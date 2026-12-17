
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Modaxa.Domain.Entities;
using Modaxa.Infrastructure.Identity;

namespace Modaxa.Infrastructure.Persistence
{
    public class AppDbContext
        : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public AppDbContext(
            DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Products => 
            Set<Product>();

        public DbSet<Category> Categories => 
            Set<Category>();

        public DbSet<ProductImage> ProductImages =>
            Set<ProductImage>();

        public DbSet<ProductCategory> ProductCategories =>
            Set<ProductCategory>();

        public DbSet<RefreshToken> RefreshTokens => 
            Set<RefreshToken>();

        public DbSet<Workspace> Workspaces => Set<Workspace>();

        public DbSet<WorkspaceMember> WorkspaceMembers
            => Set<WorkspaceMember>();

        public DbSet<Store> Stores => Set<Store>();

        public DbSet<StoreCredential> StoreCredentials
            => Set<StoreCredential>();

        public DbSet<ProductListing> ProductListings
            => Set<ProductListing>();

        public DbSet<PublishJob> PublishJobs
            => Set<PublishJob>();

        public DbSet<StoreOAuthAttempt> StoreOAuthAttempts
            => Set<StoreOAuthAttempt>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AppDbContext).Assembly);

            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(x => x.FirstName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.LastName)
                    .HasMaxLength(100)
                    .IsRequired();
            });
        }
    }
}
