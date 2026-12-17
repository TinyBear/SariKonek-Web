using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SariKonek.Web.Models;

namespace SariKonek.Web.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Store> Stores => Set<Store>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Store QR identifiers must be unique.
        modelBuilder.Entity<Store>()
            .HasIndex(store => store.QRCodeIdentifier)
            .IsUnique();

        // Use fixed precision for monetary values.
        modelBuilder.Entity<Product>()
            .Property(product => product.Price)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Order>()
            .Property(order => order.TotalAmount)
            .HasPrecision(10, 2);

        modelBuilder.Entity<OrderItem>()
            .Property(item => item.UnitPrice)
            .HasPrecision(10, 2);

        // Store -> owner: do not cascade-delete an Identity user.
        modelBuilder.Entity<Store>()
            .HasOne(store => store.Owner)
            .WithMany(user => user.OwnedStores)
            .HasForeignKey(store => store.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Store -> products: deleting a store deletes its catalog products.
        modelBuilder.Entity<Product>()
            .HasOne(product => product.Store)
            .WithMany(store => store.Products)
            .HasForeignKey(product => product.StoreId)
            .OnDelete(DeleteBehavior.Cascade);

        // Customer -> orders: preserve order ownership/history.
        modelBuilder.Entity<Order>()
            .HasOne(order => order.Customer)
            .WithMany(user => user.CustomerOrders)
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Store -> orders: preserve orders associated with a store.
        modelBuilder.Entity<Order>()
            .HasOne(order => order.Store)
            .WithMany(store => store.Orders)
            .HasForeignKey(order => order.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        // Order -> order items: an order owns its line items.
        modelBuilder.Entity<OrderItem>()
            .HasOne(item => item.Order)
            .WithMany(order => order.Items)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Product -> order items: preserve products referenced by orders.
        modelBuilder.Entity<OrderItem>()
            .HasOne(item => item.Product)
            .WithMany(product => product.OrderItems)
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Persist enum names (for example, "ReadyForPickup") in the database.
        modelBuilder.Entity<Order>()
            .Property(order => order.Status)
            .HasConversion<string>();
    }
}