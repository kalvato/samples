using Microsoft.EntityFrameworkCore;

namespace Members.Data;

/// <summary>Remembers the moment that the sample dates belong to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>People with a higher number are yours, and stay where they are.</summary>
    public int LastPerson { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample dates along with the calendar, so that somebody always joined lately.
/// Leave this file out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(ClubDb db)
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

    /// <summary>Moves the sample dates by the whole days that passed. Records that you add stay where they are.</summary>
    private static async Task MoveAsync(ClubDb db, SampleClock clock)
    {
        var days = (int)Math.Floor((DateTimeOffset.UtcNow - clock.Now).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var person in await db.People.Where(p => p.Id <= clock.LastPerson).ToListAsync())
        {
            person.JoinedOn = person.JoinedOn.AddDays(days);
            person.LeftOn = person.LeftOn?.AddDays(days);
        }

        clock.Now = clock.Now.AddDays(days);
        await db.SaveChangesAsync();
    }

    private static async Task FillAsync(ClubDb db, DateTimeOffset now)
    {
        // Name, the team above, when it meets, how many members.
        (string Name, string? Parent, string? MeetsAt, int Members)[] teams =
        [
            ("Riverside Club", null, null, 0),
            ("Office", "Riverside Club", "Monday to Friday, 9:00 to 16:00", 0),
            ("Football", "Riverside Club", null, 0),
            ("First eleven", "Football", "Tuesday and Thursday, 19:00", 9),
            ("Under 14", "Football", "Wednesday, 16:30", 8),
            ("Swimming", "Riverside Club", null, 0),
            ("Morning lanes", "Swimming", "Monday and Friday, 6:30", 6),
            ("Beginners", "Swimming", "Saturday, 10:00", 7),
            ("Climbing", "Riverside Club", "Thursday, 18:00", 6),
        ];
        var byName = new Dictionary<string, Team>();
        foreach (var (name, parent, meetsAt, _) in teams)
        {
            var team = new Team { Name = name, MeetsAt = meetsAt, Parent = parent is null ? null : byName[parent], Position = byName.Count };
            byName.Add(name, team);
            db.Add(team);
        }

        // Saved first, because teams and their leads point to each other.
        await db.SaveChangesAsync();

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        (string Name, string Team, string Role, PersonKind Kind, decimal? Pay, int Days, string? Leads)[] staff =
        [
            ("Olivia Hart", "Riverside Club", "Chair", PersonKind.Volunteer, null, 2900, "Riverside Club"),
            ("Marco Ferri", "Office", "Office manager", PersonKind.Staff, 3150m, 1700, "Office"),
            ("Hanna Vogel", "Football", "Head trainer", PersonKind.Staff, 2840m, 1240, "Football"),
            ("Samuel Okoye", "First eleven", "Trainer", PersonKind.Staff, 1950m, 610, "First eleven"),
            ("Ella Lindqvist", "Under 14", "Trainer", PersonKind.Volunteer, null, 420, "Under 14"),
            ("Tomas Novak", "Swimming", "Head trainer", PersonKind.Staff, 2790m, 980, "Swimming"),
            ("Priya Nair", "Beginners", "Swimming teacher", PersonKind.Staff, 1480m, 300, "Beginners"),
            ("Jonas Weber", "Climbing", "Trainer", PersonKind.Staff, 1620m, 760, "Climbing"),
            ("Alice Moreau", "Office", "Bookkeeper", PersonKind.Staff, 1890m, 530, null),
        ];
        foreach (var (name, team, role, kind, pay, days, leads) in staff)
        {
            var person = Add(name, "riverside.example.com", team, role, kind, today.AddDays(-days));
            person.MonthlyPay = pay;
            if (leads is not null)
            {
                byName[leads].Lead = person;
            }
        }

        string[] first = ["Aino", "Ben", "Carla", "David", "Emil", "Freya", "Goran", "Hugo", "Ines", "Jakob", "Kira", "Leo", "Maja", "Nils", "Oscar", "Paula", "Quentin", "Rosa", "Stefan", "Tilda", "Umar", "Vera", "Wilma", "Yusuf", "Zoe", "Anton", "Bianca", "Colin", "Dora", "Elias", "Fatima", "Georg", "Helga", "Ivan", "Julia", "Karl"];
        string[] last = ["Berg", "Costa", "Dahl", "Evans", "Fischer", "Garcia", "Horvat", "Ito", "Jansen", "Kaya", "Laurent"];
        string[] football = ["Goalkeeper", "Defender", "Midfielder", "Striker"];
        var index = 0;
        foreach (var (name, parent, _, members) in teams)
        {
            for (var i = 0; i < members; i++, index++)
            {
                var person = Add($"{first[index]} {last[index % last.Length]}", "mail.example.com", name, parent == "Football" ? football[i % 4] : null, PersonKind.Member, today.AddDays(-(4 + (index * 137 % 900))));
                if (index % 9 == 5)
                {
                    person.LeftOn = today.AddDays(-(index % 25) - 2);
                    person.JoinedOn = person.JoinedOn.AddDays(-60);
                }

                if (index % 11 == 3)
                {
                    person.PrivateNotes = "Pays the fee in two parts. Agreed with the office.";
                }
            }
        }

        await db.SaveChangesAsync();

        db.Add(new SampleClock { Now = now, LastPerson = await db.People.MaxAsync(p => p.Id) });
        await db.SaveChangesAsync();

        Person Add(string name, string domain, string team, string? role, PersonKind kind, DateOnly joinedOn)
        {
            // Staff have an address of the club, such as hanna@riverside.example.com.
            var address = (domain.StartsWith("river", StringComparison.Ordinal) ? name.Split(' ')[0] : name.Replace(' ', '.')).ToLowerInvariant();
            var person = new Person { Name = name, Email = $"{address}@{domain}", Phone = $"+44 20 7946 0{600 + db.People.Local.Count}", Team = byName[team], Role = role, Kind = kind, JoinedOn = joinedOn };
            db.Add(person);
            return person;
        }
    }
}
