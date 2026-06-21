using Ecommerce.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<ProductLike> ProductLikes => Set<ProductLike>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Email).UseCollation("NOCASE");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(x => x.Price).HasPrecision(12, 2);
            entity.Property(x => x.CompareAtPrice).HasPrecision(12, 2);
            entity.HasIndex(x => new { x.Category, x.IsActive });
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasIndex(x => new { x.UserId, x.ProductId }).IsUnique();
            entity.HasOne(x => x.User).WithMany(x => x.CartItems).HasForeignKey(x => x.UserId);
            entity.HasOne(x => x.Product).WithMany(x => x.CartItems).HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<ProductLike>(entity =>
        {
            entity.HasKey(x => new { x.UserId, x.ProductId });
            entity.HasOne(x => x.User).WithMany(x => x.Likes).HasForeignKey(x => x.UserId);
            entity.HasOne(x => x.Product).WithMany(x => x.Likes).HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(x => x.TotalAmount).HasPrecision(12, 2);
            entity.HasIndex(x => new { x.UserId, x.OrderDate });
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(x => x.Price).HasPrecision(12, 2);
            entity.Property(x => x.TotalPrice).HasPrecision(12, 2);
            entity.HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId);
        });
    }
}
