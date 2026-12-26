using Microsoft.EntityFrameworkCore;

namespace StockRoom.Data;

public class StockDb(DbContextOptions<StockDb> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Movement> Movements => Set<Movement>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        model.Entity<Product>(product =>
        {
            product.HasIndex(p => p.Sku).IsUnique();
            product.Property(p => p.Spare).HasComputedColumnSql("\"Stock\" - \"ReorderAt\"", stored: true);
            product.HasOne(p => p.Category).WithMany(c => c.Products).OnDelete(DeleteBehavior.Restrict);
            product.HasOne(p => p.Supplier).WithMany(s => s.Products).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Movement>().HasIndex(m => m.At);
    }
}
