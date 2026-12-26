using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Members.Data;

public class ClubDb(DbContextOptions<ClubDb> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Person> People => Set<Person>();

    public DbSet<Team> Teams => Set<Team>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Team>(team =>
        {
            team.HasIndex(t => t.Name).IsUnique();
            team.HasOne(t => t.Parent).WithMany().OnDelete(DeleteBehavior.Restrict);
            team.HasOne(t => t.Lead).WithMany().OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<Person>(person =>
        {
            person.HasIndex(p => p.Email).IsUnique();
            person.HasOne(p => p.Team).WithMany(t => t.People).OnDelete(DeleteBehavior.Restrict);
            person.Property(p => p.MonthlyPay).HasPrecision(10, 2);
        });
    }
}
