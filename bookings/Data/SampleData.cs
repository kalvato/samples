using Microsoft.EntityFrameworkCore;

namespace Bookings.Data;

/// <summary>Remembers the day that the sample appointments are built around.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Appointments with a higher number are yours, and stay where they are.</summary>
    public int LastAppointment { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample appointments along with the calendar, so that this month is never empty.
/// Leave this file out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(BookingsDb db)
    {
        // Good enough to try things out. A real app uses migrations.
        await db.Database.EnsureCreatedAsync();
        var clock = await db.SampleClocks.SingleOrDefaultAsync();
        if (clock is null)
        {
            await FillAsync(db, DateTimeOffset.UtcNow);
        }
        else
        {
            await MoveAsync(db, clock);
        }
    }

    /// <summary>
    /// Moves the sample appointments by whole weeks, so that each stays on its weekday, and closes the ones that are over.
    /// Appointments that you add stay as they are.
    /// </summary>
    private static async Task MoveAsync(BookingsDb db, SampleClock clock)
    {
        var (last, now) = (clock.Now, DateTimeOffset.UtcNow);
        var days = Math.Floor((now - last).TotalDays / 7) * 7;
        foreach (var appointment in await db.Appointments.Where(a => a.Id <= clock.LastAppointment).ToListAsync())
        {
            if (days > 0)
            {
                // Over local time, so that nine in the morning stays nine when the clocks change.
                appointment.StartsAt = Move(appointment.StartsAt);
                appointment.EndsAt = Move(appointment.EndsAt);
                appointment.BookedAt = Move(appointment.BookedAt);
            }

            appointment.Status = (appointment.Status, appointment.EndsAt < now) switch
            {
                (AppointmentStatus.Booked or AppointmentStatus.Confirmed, true) => AppointmentStatus.Done,
                (AppointmentStatus.Done or AppointmentStatus.Missed, false) => AppointmentStatus.Confirmed,
                (var status, _) => status,
            };
        }

        clock.Now = last.AddDays(days);
        await db.SaveChangesAsync();

        DateTimeOffset Move(DateTimeOffset date) => OpeningHours.ToUtc(OpeningHours.ToLocal(date).AddDays(days));
    }

    private static async Task FillAsync(BookingsDb db, DateTimeOffset now)
    {
        // The same appointments come out every time, around the current day.
        var random = new Random(5);

        List<Service> services =
        [
            new() { Name = "Haircut", Minutes = 45, Price = 42 }, new() { Name = "Wash, cut and dry", Minutes = 60, Price = 58 },
            new() { Name = "Color", Minutes = 120, Price = 115 }, new() { Name = "Highlights", Minutes = 150, Price = 140 },
            new() { Name = "Beard trim", Minutes = 30, Price = 22 }, new() { Name = "Children's cut", Minutes = 30, Price = 25 },
            new() { Name = "Styling for an event", Minutes = 90, Price = 85 },
        ];
        List<Stylist> stylists =
        [
            new() { Name = "Nora Feld", Email = "nora@example.com" }, new() { Name = "Samir Aziz", Email = "samir@example.com" }, new() { Name = "Elise Maurer", Email = "elise@example.com" },
        ];
        string[] names =
        [
            "Hannah Weber", "Oliver Bennett", "Camille Laurent", "Marco Ferri", "Ingrid Solberg", "Tom Janssen", "Lucia Romero", "Peter Novak", "Aoife Kelly",
            "Jonas Lindqvist", "Maria Costa", "Emil Hansen", "Greta Vogel", "Daniel Hughes", "Sophie Martin", "Yuki Tanaka", "Amara Okafor", "Lena Fischer",
            "Paul Moreau", "Chiara Conti", "Erik Berg", "Zoe Clark", "Mateo Garcia", "Iris de Vries",
        ];
        var clients = names.Select((name, index) => new Client
        {
            Name = name,
            Phone = $"+44 20 7946 0{200 + index}",
            Email = index % 4 == 3 ? null : $"{name.ToLowerInvariant().Replace(' ', '.')}@example.com",
            Notes = index % 8 == 2 ? "Prefers mornings." : null,
        }).ToList();

        // From nine weeks ago to five weeks ahead. The days ahead are filled less and less.
        var today = OpeningHours.ToLocal(now).Date;
        for (var day = today.AddDays(-63); day <= today.AddDays(35); day = day.AddDays(1))
        {
            if (day.DayOfWeek == DayOfWeek.Sunday)
            {
                continue;
            }

            var ahead = (day - today).Days;
            foreach (var stylist in stylists)
            {
                // Each stylist has at most two appointments a day, so that a month stays readable.
                foreach (var hour in new[] { 9 + random.Next(3), 13 + random.Next(3) })
                {
                    if (random.NextDouble() > (ahead <= 0 ? 0.62 : 0.62 - (ahead * 0.013)))
                    {
                        continue;
                    }

                    var service = services[random.Next(services.Count)];
                    var start = OpeningHours.ToUtc(day.AddHours(hour).AddMinutes(random.Next(2) * 30));
                    var end = start.AddMinutes(service.Minutes);
                    var chance = random.Next(100);
                    db.Add(new Appointment
                    {
                        Client = clients[random.Next(clients.Count)],
                        Service = service,
                        Stylist = stylist,
                        StartsAt = start,
                        EndsAt = end,
                        Price = service.Price,
                        BookedAt = (start < now ? start : now).AddDays(-1 - random.Next(12)),
                        Status = chance < 7 ? AppointmentStatus.Cancelled
                            : end < now ? chance < 12 ? AppointmentStatus.Missed : AppointmentStatus.Done
                            : ahead > 6 && chance < 60 ? AppointmentStatus.Booked : AppointmentStatus.Confirmed,
                    });
                }
            }
        }

        db.AddRange(services);
        db.AddRange(stylists);
        db.AddRange(clients);
        await db.SaveChangesAsync();

        db.Add(new SampleClock
        {
            Now = now,
            LastAppointment = await db.Appointments.MaxAsync(x => x.Id),
        });
        await db.SaveChangesAsync();
    }
}
