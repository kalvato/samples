using Microsoft.EntityFrameworkCore;

namespace CustomerPortal.Data;

public class StudioDb(DbContextOptions<StudioDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<CustomerUser> CustomerUsers => Set<CustomerUser>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Request> Requests => Set<Request>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Customer>().HasIndex(c => c.Name).IsUnique();
        model.Entity<CustomerUser>().HasIndex(u => new { u.UserId, u.CustomerId }).IsUnique();
        model.Entity<Project>(project =>
        {
            project.HasOne(p => p.Customer).WithMany(c => c.Projects).OnDelete(DeleteBehavior.Restrict);
            project.Property(p => p.Budget).HasPrecision(12, 2);
        });
        model.Entity<Request>(request =>
        {
            request.HasIndex(r => r.SentAt);
            request.HasOne(r => r.Customer).WithMany().OnDelete(DeleteBehavior.Restrict);
            request.HasOne(r => r.Project).WithMany().OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Invoice>(invoice =>
        {
            invoice.HasIndex(i => i.Number).IsUnique();
            invoice.HasOne(i => i.Customer).WithMany().OnDelete(DeleteBehavior.Restrict);
            invoice.Property(i => i.Amount).HasPrecision(12, 2);
        });
    }
}
