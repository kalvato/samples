using Microsoft.EntityFrameworkCore;

namespace Bookings.Data;

public class BookingsDb(DbContextOptions<BookingsDb> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<Stylist> Stylists => Set<Stylist>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model) => model.Entity<Appointment>(appointment =>
    {
        appointment.HasIndex(a => new { a.StylistId, a.StartsAt });
        appointment.HasIndex(a => a.StartsAt);
        appointment.HasOne(a => a.Client).WithMany(c => c.Appointments).OnDelete(DeleteBehavior.Restrict);
        appointment.HasOne(a => a.Service).WithMany().OnDelete(DeleteBehavior.Restrict);
        appointment.HasOne(a => a.Stylist).WithMany(s => s.Appointments).OnDelete(DeleteBehavior.Restrict);
    });
}
