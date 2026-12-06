using FinalProject.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FinalProject.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<SellerRequest> SellerRequests { get; set; } = null!;
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<WishlistItem> WishlistItems { get; set; }
        public DbSet<CartItem> CartItems { get; set; }

        // Student 5: Orders
        public DbSet<Order> Orders { get; set; } = null!;
        public DbSet<OrderItem> OrderItems { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<SellerRequest>(entity =>
            {
                entity.HasIndex(e => e.UserId);

                // Requesting user - if the user is deleted, delete their requests.
                entity.HasOne(e => e.User)
                      .WithMany(u => u.SellerRequests)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Reviewing admin - Restrict avoids multiple cascade paths
                entity.HasOne(e => e.ReviewedByAdmin)
                      .WithMany()
                      .HasForeignKey(e => e.ReviewedByAdminId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // A category that still has products cannot be deleted
            builder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Product -> Seller (ApplicationUser)
            builder.Entity<Product>()
                .HasOne(p => p.Seller)
                .WithMany()
                .HasForeignKey(p => p.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            // =========================
            // Reviews
            // =========================

            builder.Entity<Review>(e =>
            {
                // One review per user per product
                e.HasIndex(r => new { r.ProductId, r.UserId })
                 .IsUnique();

                e.HasOne(r => r.Product)
                 .WithMany(p => p.Reviews)
                 .HasForeignKey(r => r.ProductId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Restrict avoids SQL Server multiple cascade paths
                e.HasOne(r => r.User)
                 .WithMany()
                 .HasForeignKey(r => r.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Rating must be between 1 and 5
                e.ToTable(t => t.HasCheckConstraint(
                    "CK_Reviews_Rating",
                    "[Rating] BETWEEN 1 AND 5"));
            });

            // =========================
            // Wishlist
            // =========================

            builder.Entity<WishlistItem>(e =>
            {
                // A product can be in a user's wishlist only once
                e.HasIndex(w => new { w.UserId, w.ProductId })
                 .IsUnique();

                e.HasOne(w => w.Product)
                 .WithMany(p => p.WishlistItems)
                 .HasForeignKey(w => w.ProductId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(w => w.User)
                 .WithMany()
                 .HasForeignKey(w => w.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ---------- Student 4: CartItem configuration ----------
            builder.Entity<CartItem>(entity =>
            {
                // A customer can only have ONE row per product (quantity is increased instead).
                entity.HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();

                // Restrict (not Cascade) on the user avoids SQL Server's
                // "multiple cascade paths" error. Users are suspended, not deleted.
                entity.HasOne(c => c.User)
                      .WithMany()
                      .HasForeignKey(c => c.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                // If an admin deletes a product, its cart rows disappear with it.
                entity.HasOne(c => c.Product)
                      .WithMany()
                      .HasForeignKey(c => c.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ---------- Student 5: Orders ----------
            builder.Entity<Order>(entity =>
            {
                entity.HasIndex(o => o.UserId);
                entity.HasIndex(o => o.Status);

                // Orders are history: never delete them when a user changes.
                entity.HasOne(o => o.User)
                      .WithMany()
                      .HasForeignKey(o => o.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<OrderItem>(entity =>
            {
                // Used to find "orders containing my products" quickly.
                entity.HasIndex(i => i.SellerId);

                // Deleting an order deletes its items.
                entity.HasOne(i => i.Order)
                      .WithMany(o => o.Items)
                      .HasForeignKey(i => i.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                // If an admin deletes a product, keep the order line (ProductId becomes NULL).
                entity.HasOne(i => i.Product)
                      .WithMany()
                      .HasForeignKey(i => i.ProductId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}