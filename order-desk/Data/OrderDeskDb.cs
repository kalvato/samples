using Microsoft.EntityFrameworkCore;

namespace OrderDesk.Data;

public class OrderDeskDb(DbContextOptions<OrderDeskDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    public DbSet<Payment> Payments => Set<Payment>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        model.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        model.Entity<Order>(order =>
        {
            order.HasIndex(o => o.Number).IsUnique();
            order.HasIndex(o => o.PlacedAt);
            order.HasOne(o => o.Customer).WithMany(c => c.Orders).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<OrderLine>().HasOne(l => l.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
}
