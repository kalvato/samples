using Microsoft.EntityFrameworkCore;

namespace CustomerRecords.Data;

public class CustomerDb(DbContextOptions<CustomerDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Contact> Contacts => Set<Contact>();

    public DbSet<Conversation> Conversations => Set<Conversation>();

    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<TeamMember>().HasIndex(m => m.UserId).IsUnique();
        model.Entity<Customer>(customer =>
        {
            customer.HasIndex(c => c.Name).IsUnique();
            customer.HasOne(c => c.Owner).WithMany(m => m.Customers).OnDelete(DeleteBehavior.SetNull);
        });
        model.Entity<Conversation>().HasIndex(c => c.At);
    }
}
