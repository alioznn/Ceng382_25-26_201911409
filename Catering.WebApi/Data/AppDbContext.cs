using Catering.WebApi.Models;
using Microsoft.EntityFrameworkCore;

namespace Catering.WebApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<CatererProfile> CatererProfiles => Set<CatererProfile>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<MenuItemOptionGroup> MenuItemOptionGroups => Set<MenuItemOptionGroup>();
    public DbSet<MenuItemOption> MenuItemOptions => Set<MenuItemOption>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<CartItemOption> CartItemOptions => Set<CartItemOption>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderItemOption> OrderItemOptions => Set<OrderItemOption>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<SystemLog> SystemLogs => Set<SystemLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.Property(x => x.PasswordHash).HasMaxLength(500);
            e.HasOne(x => x.CatererProfile)
                .WithOne(x => x.AppUser)
                .HasForeignKey<CatererProfile>(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Cart)
                .WithOne(x => x.AppUser)
                .HasForeignKey<Cart>(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CatererProfile>(e =>
        {
            e.Property(x => x.BusinessName).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.AddressLine).HasMaxLength(500);
            e.Property(x => x.City).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(50);
        });

        modelBuilder.Entity<MenuItem>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.ImageUrl).HasMaxLength(1000);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasOne(x => x.CatererProfile)
                .WithMany(x => x.MenuItems)
                .HasForeignKey(x => x.CatererProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MenuItemOptionGroup>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.HasOne(x => x.MenuItem)
                .WithMany(x => x.OptionGroups)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MenuItemOption>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.PriceChange).HasPrecision(18, 2);
            e.HasOne(x => x.OptionGroup)
                .WithMany(x => x.Options)
                .HasForeignKey(x => x.MenuItemOptionGroupId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Cart>(e =>
        {
            e.HasIndex(x => x.AppUserId).IsUnique();
        });

        modelBuilder.Entity<CartItem>(e =>
        {
            e.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2);
            e.HasOne(x => x.Cart)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.CartId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MenuItem)
                .WithMany(x => x.CartItems)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CartItemOption>(e =>
        {
            e.HasIndex(x => new { x.CartItemId, x.MenuItemOptionId }).IsUnique();
            e.HasOne(x => x.CartItem)
                .WithMany(x => x.SelectedOptions)
                .HasForeignKey(x => x.CartItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MenuItemOption)
                .WithMany(x => x.CartItemOptions)
                .HasForeignKey(x => x.MenuItemOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.TaxAmount).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.PaymentCardLast4).HasMaxLength(4);
            e.Property(x => x.CheckoutNotes).HasMaxLength(2000);
            e.Property(x => x.ReceiptPdfPath).HasMaxLength(500);
            e.Property(x => x.AgreementPdfPath).HasMaxLength(500);
            e.HasOne(x => x.AppUser)
                .WithMany(x => x.Orders)
                .HasForeignKey(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CatererProfile)
                .WithMany(x => x.Orders)
                .HasForeignKey(x => x.CatererProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.LineTotal).HasPrecision(18, 2);
            e.HasOne(x => x.Order)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MenuItem)
                .WithMany(x => x.OrderItems)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItemOption>(e =>
        {
            e.HasIndex(x => new { x.OrderItemId, x.MenuItemOptionId }).IsUnique();
            e.HasOne(x => x.OrderItem)
                .WithMany(x => x.SelectedOptions)
                .HasForeignKey(x => x.OrderItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MenuItemOption)
                .WithMany(x => x.OrderItemOptions)
                .HasForeignKey(x => x.MenuItemOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Rating>(e =>
        {
            e.Property(x => x.Comment).HasMaxLength(2000);
            e.HasOne(x => x.AppUser)
                .WithMany(x => x.RatingsWritten)
                .HasForeignKey(x => x.AppUserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MenuItem)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CatererProfile)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.CatererProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SystemLog>(e =>
        {
            e.Property(x => x.Message).HasMaxLength(1000);
            e.Property(x => x.Details).HasMaxLength(8000);
            e.HasOne(x => x.AppUser)
                .WithMany(x => x.SystemLogs)
                .HasForeignKey(x => x.AppUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
