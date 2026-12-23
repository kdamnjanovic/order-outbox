using Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public class ShopContext(DbContextOptions<ShopContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        var product = modelBuilder.Entity<Product>();
        product.Property(p => p.Name).HasMaxLength(120);
        product.Property(p => p.Description).HasMaxLength(500);
        product.Property(p => p.Price).HasPrecision(12, 2);
        product.ToTable(t => t.HasCheckConstraint("CK_Price", "[Price] > 0"));
        product.HasData(new { Id = 1, Name = "Notebook", Price = 450m, IsActive = true },
                        new { Id = 2, Name = "Pencil", Price = 75m, IsActive = true });

        modelBuilder.Entity<Order>().HasOne(o => o.User).WithMany(u => u.Orders)
            .HasForeignKey(o => o.UserId).OnDelete(DeleteBehavior.Restrict);

        var item = modelBuilder.Entity<OrderItem>();
        item.HasKey(i => new { i.OrderId, i.ProductId });
        item.HasOne(i => i.Order).WithMany(o => o.Items).HasForeignKey(i => i.OrderId);
        item.HasOne(i => i.Product).WithMany(p => p.Items)
            .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        item.Property(i => i.UnitPrice).HasPrecision(12, 2);
        item.ToTable(t => t.HasCheckConstraint("CK_Item", "[Quantity] > 0 AND [UnitPrice] > 0"));

        var message = modelBuilder.Entity<OutboxMessage>();
        message.HasOne(m => m.Order).WithOne(o => o.Confirmation)
            .HasForeignKey<OutboxMessage>(m => m.OrderId).OnDelete(DeleteBehavior.Restrict);
        message.HasIndex(m => m.OrderId).IsUnique();
        message.HasIndex(m => new { m.SentAtUtc, m.NextAttemptUtc });
        message.Property(m => m.Recipient).HasMaxLength(256);
        message.Property(m => m.LastError).HasMaxLength(500);
    }
}
