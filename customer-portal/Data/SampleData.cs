using Kalvato.Files;
using Microsoft.EntityFrameworkCore;

namespace CustomerPortal.Data;

/// <summary>Remembers the moment that the sample dates belong to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Projects with a higher number are yours, and stay where they are.</summary>
    public int LastProject { get; set; }

    /// <summary>Requests with a higher number are yours, and stay where they are.</summary>
    public int LastRequest { get; set; }

    /// <summary>Invoices with a higher number are yours, and stay where they are.</summary>
    public int LastInvoice { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample dates along with the calendar, so that there is always work in progress.
/// Leave this file and the folder Files out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(StudioDb db, IFileStore files)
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

        await AddFilesAsync(files);
    }

    /// <summary>Moves the sample dates by the whole days that passed. Records that you add stay where they are.</summary>
    private static async Task MoveAsync(StudioDb db, SampleClock clock)
    {
        var days = (int)Math.Floor((DateTimeOffset.UtcNow - clock.Now).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var project in await db.Projects.Where(p => p.Id <= clock.LastProject).ToListAsync())
        {
            project.DueOn = project.DueOn.AddDays(days);
        }

        foreach (var request in await db.Requests.Where(r => r.Id <= clock.LastRequest).ToListAsync())
        {
            request.SentAt = request.SentAt.AddDays(days);
        }

        foreach (var invoice in await db.Invoices.Where(i => i.Id <= clock.LastInvoice).ToListAsync())
        {
            (invoice.IssuedOn, invoice.DueOn) = (invoice.IssuedOn.AddDays(days), invoice.DueOn.AddDays(days));
        }

        clock.Now = clock.Now.AddDays(days);
        await db.SaveChangesAsync();
    }

    /// <summary>Puts the sample files where the panels keep their uploads.</summary>
    private static async Task AddFilesAsync(IFileStore files)
    {
        var assembly = typeof(SampleData).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".pdf", StringComparison.Ordinal)))
        {
            await using var existing = await files.OpenAsync("projects/" + name, default);
            if (existing is null)
            {
                await using var file = assembly.GetManifestResourceStream(name)!;
                await files.SaveAsync("projects/" + name, file, "application/pdf", default);
            }
        }
    }

    private static async Task FillAsync(StudioDb db, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var customers = new[] { ("Harbour Books", "Galway"), ("Alpine Cheese", "Lucerne"), ("Lake Hotel", "Lucerne"), ("Ferri Bikes", "Turin"), ("Costa Ceramics", "Porto"), ("Bluebird Tea", "Edinburgh") }
            .ToDictionary(item => item.Item1, item => new Customer { Name = item.Item1, City = item.Item2 });
        customers["Harbour Books"].Users.Add(new() { Name = "Aoife Kelly", UserId = "aoife" });
        customers["Alpine Cheese"].Users.Add(new() { Name = "Reto Keller", UserId = "reto" });
        customers["Lake Hotel"].Users.Add(new() { Name = "Reto Keller", UserId = "reto" });
        db.AddRange(customers.Values);

        const string brief = "projects/brief.pdf", draft = "projects/first-draft.pdf";
        (string Customer, string Name, ProjectStatus Status, int Due, decimal Budget, string? Files, string Summary, string? Notes)[] projects =
        [
            ("Harbour Books", "New website", ProjectStatus.InProgress, 24, 9800m, $"{brief},{draft}", "Five pages, a calendar for readings, and a form for orders.", "The calendar takes longer than planned. Tell Aoife before the end of the week."),
            ("Harbour Books", "Signs for the shop window", ProjectStatus.Waiting, 6, 1400m, draft, "Two signs for the front, and one for the door. Please choose a color.", null),
            ("Harbour Books", "Spring catalog", ProjectStatus.Planned, 63, 3200m, null, "Twenty-four pages with the new books of the season.", "Ask for a better price at the printer."),
            ("Harbour Books", "Gift cards", ProjectStatus.Done, -31, 650m, draft, "Three designs, printed on thick paper.", null),
            ("Alpine Cheese", "Labels for six cheeses", ProjectStatus.InProgress, 15, 4100m, brief, "One family of labels, with a color for each cheese.", "They may add two more."),
            ("Alpine Cheese", "Photos of the cellar", ProjectStatus.Done, -18, 1900m, null, "Thirty pictures for the website and the press.", null),
            ("Lake Hotel", "Menu and room folder", ProjectStatus.Waiting, 9, 2700m, draft, "A new look for the menu, in three languages. We need the final prices.", null),
            ("Lake Hotel", "Winter campaign", ProjectStatus.Planned, 41, 5600m, brief, "Posters, a page on the website and a short film.", "The film is not in the budget yet."),
            ("Ferri Bikes", "Stand for the bike fair", ProjectStatus.InProgress, 12, 7400m, brief, "Six meters of wall, a counter and light.", null),
            ("Costa Ceramics", "Packaging", ProjectStatus.InProgress, 33, 3900m, null, "Boxes that protect a bowl without any plastic.", null),
            ("Bluebird Tea", "Tins for the anniversary", ProjectStatus.Planned, 52, 2950m, null, "Three tins that belong together.", "Wait for the measures of the supplier."),
        ];
        var byName = new Dictionary<string, Project>();
        foreach (var (customer, name, status, due, budget, files, summary, notes) in projects)
        {
            var project = new Project { Customer = customers[customer], Name = name, Status = status, DueOn = today.AddDays(due), Budget = budget, Files = files, Summary = summary, InternalNotes = notes };
            byName.Add(name, project);
            db.Add(project);
        }

        (string Customer, string? Project, string By, string? ById, double Days, string Subject, string Message, string? Answer)[] requests =
        [
            ("Harbour Books", "New website", "Aoife Kelly", "aoife", 0.2, "Can we show two readings on one day?", "In March we have one in the morning and one in the evening.", null),
            ("Harbour Books", "Gift cards", "Aoife Kelly", "aoife", 34.4, "Fifty more cards", "They are nearly sold out. Can you print another fifty?", "Yes, they are on the way. You have them on Thursday."),
            ("Alpine Cheese", "Labels for six cheeses", "Reto Keller", "reto", 1.6, "Is there room for a seal?", "The new seal is round, about two centimeters.", null),
            ("Lake Hotel", "Menu and room folder", "Reto Keller", "reto", 5.1, "French texts", "Do you need them as one file, or one for each page?", "One file is perfect."),
            ("Ferri Bikes", null, "Marco Ferri", null, 2.7, "Logo for a jersey", "The team needs our logo in one color.", null),
        ];
        foreach (var (customer, project, by, byId, days, subject, message, answer) in requests)
        {
            db.Add(new Request
            {
                Customer = customers[customer],
                Project = project is null ? null : byName[project],
                SentBy = by,
                SentById = byId,
                SentAt = now.AddDays(-days),
                Subject = subject,
                Message = message,
                Answer = answer,
                Status = answer is null ? RequestStatus.New : RequestStatus.Answered,
            });
        }

        (string Customer, string Description, decimal Amount, int Days, bool Paid)[] invoices =
        [
            ("Harbour Books", "Gift cards", 650m, 29, true), ("Harbour Books", "New website, first part", 3900m, 12, false), ("Harbour Books", "Fifty more gift cards", 95m, 3, false),
            ("Alpine Cheese", "Photos of the cellar", 1900m, 16, false), ("Alpine Cheese", "Labels, first part", 1600m, 44, true), ("Lake Hotel", "Menu, first part", 1100m, 38, true),
            ("Lake Hotel", "Menu, second part", 900m, 7, false), ("Ferri Bikes", "Plan for the stand", 1850m, 51, false), ("Costa Ceramics", "Packaging, first part", 1300m, 21, true),
        ];
        var number = 1040;
        foreach (var (customer, description, amount, days, paid) in invoices.OrderByDescending(invoice => invoice.Days))
        {
            db.Add(new Invoice { Customer = customers[customer], Number = $"N-{++number}", Description = description, Amount = amount, IssuedOn = today.AddDays(-days), DueOn = today.AddDays(30 - days), Status = paid ? InvoiceStatus.Paid : InvoiceStatus.Open });
        }

        await db.SaveChangesAsync();

        db.Add(new SampleClock
        {
            Now = now,
            LastProject = await db.Projects.MaxAsync(p => p.Id),
            LastRequest = await db.Requests.MaxAsync(r => r.Id),
            LastInvoice = await db.Invoices.MaxAsync(i => i.Id),
        });
        await db.SaveChangesAsync();
    }
}
