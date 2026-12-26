using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data;

public class HelpDeskDb(DbContextOptions<HelpDeskDb> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<Reply> Replies => Set<Reply>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        model.Entity<Ticket>(ticket =>
        {
            ticket.HasIndex(t => t.CreatedAt);
            ticket.HasIndex(t => new { t.Status, t.DueAt });
            ticket.HasOne(t => t.Customer).WithMany(c => c.Tickets).OnDelete(DeleteBehavior.Restrict);
            ticket.HasOne(t => t.Assignee).WithMany(m => m.Tickets).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
