using Kalvato.Files;
using Microsoft.EntityFrameworkCore;

namespace CustomerRecords.Data;

/// <summary>Remembers the moment that the sample conversations lead up to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Customers with a higher number are yours, and stay where they are.</summary>
    public int LastCustomer { get; set; }

    /// <summary>Conversations with a higher number are yours, and stay where they are.</summary>
    public int LastConversation { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample dates along with the calendar, so that there is always somebody to call today.
/// Leave this file and the folder Files out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(CustomerDb db, IFileStore files)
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

    /// <summary>Moves the sample dates by the whole days that passed. Customers and conversations that you add stay where they are.</summary>
    private static async Task MoveAsync(CustomerDb db, SampleClock clock)
    {
        var last = clock.Now;
        var days = (int)Math.Floor((DateTimeOffset.UtcNow - last).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var customer in await db.Customers.Include(c => c.Conversations).Where(c => c.Id <= clock.LastCustomer).ToListAsync())
        {
            customer.AddedAt = customer.AddedAt.AddDays(days);

            // Once you log a conversation, the dates of the contact are yours too.
            if (customer.Conversations.TrueForAll(c => c.Id <= clock.LastConversation))
            {
                customer.LastContactAt = customer.LastContactAt?.AddDays(days);
                customer.NextContactOn = customer.NextContactOn?.AddDays(days);
            }

            foreach (var conversation in customer.Conversations.Where(c => c.Id <= clock.LastConversation))
            {
                conversation.At = conversation.At.AddDays(days);
            }
        }

        clock.Now = last.AddDays(days);
        await db.SaveChangesAsync();
    }

    /// <summary>Puts the sample files where the panel keeps its uploads.</summary>
    private static async Task AddFilesAsync(IFileStore files)
    {
        var assembly = typeof(SampleData).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".pdf", StringComparison.Ordinal)))
        {
            await using var existing = await files.OpenAsync("customers/" + name, default);
            if (existing is null)
            {
                await using var file = assembly.GetManifestResourceStream(name)!;
                await files.SaveAsync("customers/" + name, file, "application/pdf", default);
            }
        }
    }

    private static async Task FillAsync(CustomerDb db, DateTimeOffset now)
    {
        // The same customers come out every time.
        var random = new Random(8);
        TeamMember[] team = [new() { Name = "Robin Clarke", UserId = "robin" }, new() { Name = "Mina Patel", UserId = "mina" }, new() { Name = "Felix Braun", UserId = "felix" }];

        // A maker of boxes and bags, and the shops that buy them.
        (string Name, string Industry, string City, string Country, string Person, string Role)[] firms =
        [
            ("Harbour Books", "Bookshop", "Galway", "Ireland", "Aoife Kelly", "Owner"), ("Ferri Bikes", "Bicycles", "Turin", "Italy", "Marco Ferri", "Owner"),
            ("Janssen Flowers", "Florist", "Amsterdam", "Netherlands", "Tom Janssen", "Owner"), ("Hansen Bakery", "Bakery", "Aarhus", "Denmark", "Emil Hansen", "Owner"),
            ("Costa Ceramics", "Homeware", "Porto", "Portugal", "Maria Costa", "Founder"), ("Lindqvist Foto", "Photography", "Gothenburg", "Sweden", "Jonas Lindqvist", "Owner"),
            ("Atelier Laurent", "Fashion", "Lyon", "France", "Camille Laurent", "Designer"), ("Weber Printing", "Printing", "Berlin", "Germany", "Hannah Weber", "Managing director"),
            ("Casa Romero", "Homeware", "Valencia", "Spain", "Lucia Romero", "Owner"), ("Novak Tools", "Hardware", "Prague", "Czech Republic", "Peter Novak", "Head of purchasing"),
            ("Bennett & Sons", "Clothing", "Bristol", "United Kingdom", "Oliver Bennett", "Partner"), ("Nordlys Candles", "Homeware", "Bergen", "Norway", "Ingrid Solberg", "Founder"),
            ("Vogel Chocolates", "Food", "Vienna", "Austria", "Greta Vogel", "Owner"), ("Mill Road Coffee", "Food", "Cambridge", "United Kingdom", "Daniel Hughes", "Manager"),
            ("Studio Elbe", "Stationery", "Hamburg", "Germany", "Lena Fischer", "Creative director"), ("Papier Martin", "Stationery", "Nantes", "France", "Sophie Martin", "Owner"),
            ("Alpine Cheese", "Food", "Lucerne", "Switzerland", "Reto Keller", "Sales manager"), ("Green Corner", "Florist", "Leeds", "United Kingdom", "Grace Miller", "Owner"),
            ("Tesoro Jewels", "Jewellery", "Florence", "Italy", "Chiara Conti", "Owner"), ("Oslo Outdoor", "Sports", "Oslo", "Norway", "Henrik Dahl", "Head of purchasing"),
            ("Tiny Steps", "Toys", "Ghent", "Belgium", "Noor Peeters", "Founder"), ("Bluebird Tea", "Food", "Edinburgh", "United Kingdom", "Fiona Stewart", "Owner"),
            ("Kaya Textiles", "Fashion", "Rotterdam", "Netherlands", "Deniz Kaya", "Buyer"), ("Granit Kitchen", "Homeware", "Helsinki", "Finland", "Aino Virtanen", "Buyer"),
        ];
        string[] helpers = ["Alex Morgan", "Eva Lund", "Milo Rossi", "Ana Silva", "Jan Vos", "Ida Berg"];
        string[] tags = ["wholesale", "newsletter", "christmas", "recycled", "pays-early", "large-orders"];
        (ConversationKind Kind, string Text)[] talks =
        [
            (ConversationKind.Call, "They like the new recycled bags and asked for a sample of each size."),
            (ConversationKind.Meeting, "Went through the price list together. They want to start with the small boxes."),
            (ConversationKind.Email, "Sent the new price list and the dates for the next deliveries."),
            (ConversationKind.Call, "The last delivery came a day late. I promised to call before the next one leaves."),
            (ConversationKind.Meeting, "Visited the shop. There is little room in the store, so smaller deliveries suit them better."),
            (ConversationKind.Email, "They confirmed the design with their logo. Printing can begin."),
            (ConversationKind.Call, "No decision yet. The budget for the new season comes first."),
            (ConversationKind.Email, "Answered a question about the deposit for printed labels."),
        ];

        var today = DateOnly.FromDateTime(DateTime.Today);
        for (var index = 0; index < firms.Length; index++)
        {
            var firm = firms[index];
            var stage = (index % 8) switch { 3 or 6 => Stage.Lead, 5 => Stage.AtRisk, _ => index % 11 == 7 ? Stage.Former : Stage.Active };
            var site = firm.Name.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-') + ".example.com";
            var owner = team[index % team.Length];
            var added = now.AddDays(-(stage == Stage.Lead ? 6 + (index * 1.5) : 45 + (index * 21)));
            var customer = new Customer
            {
                Name = firm.Name,
                Stage = stage,
                Industry = firm.Industry,
                Website = "https://" + site,
                Phone = $"+44 20 7946 0{400 + index}",
                Address = $"{3 + (index * 7)} Market Street",
                City = firm.City,
                Country = firm.Country,
                Tags = string.Join(',', tags.Where((_, tag) => (index + (tag * tag)) % 4 == 0)),
                Files = (index % 4) switch { 0 => "customers/agreement.pdf,customers/price-list.pdf", 1 => "customers/visit-report.pdf", 2 => "customers/price-list.pdf", _ => null },
                Owner = index == 14 ? null : owner,
                AddedAt = added,
                Contacts = { new Contact { Name = firm.Person, Role = firm.Role, Email = $"{firm.Person.Split(' ')[0].ToLowerInvariant()}@{site}", Phone = $"+44 20 7946 0{500 + index}" } },
            };
            if (index % 3 != 1)
            {
                var helper = helpers[index % helpers.Length];
                customer.Contacts.Add(new Contact { Name = helper, Role = index % 2 == 0 ? "Bookkeeping" : "Shop", Email = $"{helper.Split(' ')[0].ToLowerInvariant()}@{site}" });
            }

            // The last conversation was a few days ago. Older ones lie a few weeks apart.
            var at = now.AddDays(-1 - (index * 5 % 17)).AddHours(-random.Next(6));
            customer.LastContactAt = at > added ? at : added;
            for (var number = 0; number < 6 && at > added; number++)
            {
                var talk = talks[(index + (number * 3)) % talks.Length];
                customer.Conversations.Add(new Conversation { Kind = talk.Kind, Summary = talk.Text, At = at, By = owner.Name });
                at = at.AddDays(-9 - random.Next(24));
            }

            customer.NextContactOn = stage == Stage.Former ? null : today.AddDays(Math.Max((index * 7 % 20) - 3, -(index * 5 % 17)));
            db.Add(customer);
        }

        db.AddRange(team);
        await db.SaveChangesAsync();

        db.Add(new SampleClock
        {
            Now = now,
            LastCustomer = await db.Customers.MaxAsync(x => x.Id),
            LastConversation = await db.Set<Conversation>().MaxAsync(x => x.Id),
        });
        await db.SaveChangesAsync();
    }
}
