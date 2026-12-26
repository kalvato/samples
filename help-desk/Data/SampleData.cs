using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data;

/// <summary>Remembers the moment that the sample tickets lead up to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Tickets with a higher number are yours, and stay where they are.</summary>
    public int LastTicket { get; set; }

    /// <summary>Replies with a higher number are yours, and stay where they are.</summary>
    public int LastReply { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample tickets along with the calendar, so that the last weeks are never empty.
/// Leave this file out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(HelpDeskDb db)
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

    /// <summary>Moves the sample tickets by the whole days that passed. Tickets that you add stay where they are.</summary>
    private static async Task MoveAsync(HelpDeskDb db, SampleClock clock)
    {
        var last = clock.Now;
        var days = Math.Floor((DateTimeOffset.UtcNow - last).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var ticket in await db.Tickets.Include(t => t.Replies).Where(t => t.Id <= clock.LastTicket).ToListAsync())
        {
            ticket.CreatedAt = ticket.CreatedAt.AddDays(days);
            ticket.DueAt = ticket.DueAt.AddDays(days);
            ticket.SolvedAt = ticket.SolvedAt <= last ? ticket.SolvedAt.Value.AddDays(days) : ticket.SolvedAt;
            foreach (var reply in ticket.Replies.Where(r => r.Id <= clock.LastReply))
            {
                reply.SentAt = reply.SentAt.AddDays(days);
            }
        }

        clock.Now = last.AddDays(days);
        await db.SaveChangesAsync();
    }

    private static async Task FillAsync(HelpDeskDb db, DateTimeOffset now)
    {
        // The same tickets come out every time.
        var random = new Random(3);

        List<TeamMember> team = [new() { Name = "Robin Clarke", UserId = "robin" }, new() { Name = "Mina Patel" }, new() { Name = "Felix Braun" }, new() { Name = "Clara Nunes" }];
        (string Name, string Company)[] people =
        [
            ("Hannah Weber", "Weber Printing"), ("Oliver Bennett", "Bennett & Sons"), ("Camille Laurent", "Atelier Laurent"), ("Marco Ferri", "Ferri Bikes"),
            ("Ingrid Solberg", "Nordlys Travel"), ("Tom Janssen", "Janssen Flowers"), ("Lucia Romero", "Casa Romero"), ("Peter Novak", "Novak Tools"),
            ("Aoife Kelly", "Harbour Books"), ("Jonas Lindqvist", "Lindqvist Foto"), ("Maria Costa", "Costa Ceramics"), ("Emil Hansen", "Hansen Bakery"),
        ];
        var customers = people.Select(person => new Customer
        {
            Name = person.Name,
            Company = person.Company,
            Email = $"{person.Name.ToLowerInvariant().Replace(' ', '.')}@example.com",
        }).ToList();

        (string Subject, string Description, string Answer, TicketTopic Topic, TicketPriority Priority)[] requests =
        [
            ("I cannot sign in any more", "Since this morning the page says that my password is wrong. I did not change it.", "I sent you a link to set a new password. Does it work now?", TicketTopic.Problem, TicketPriority.High),
            ("Invoice shows the old address", "We moved last month. Can you put the new address on the last invoice?", "The invoice has the new address now. You can download it again.", TicketTopic.Billing, TicketPriority.Normal),
            ("How do I add a colleague?", "I would like to give a colleague access to our account.", "Open Settings, then People, and choose Invite.", TicketTopic.Question, TicketPriority.Low),
            ("The export stops halfway", "The file only has the first 500 rows. We need all of them for our accountant.", "Which month did you choose? I would like to try the same export.", TicketTopic.Problem, TicketPriority.High),
            ("Charged twice this month", "There are two payments on our card for the same invoice.", "You are right, and the second payment is on its way back to you.", TicketTopic.Billing, TicketPriority.Urgent),
            ("A darker theme would be nice", "We work in a dark studio, and the white pages are very bright.", "Thank you, I passed this on to the people who plan the next version.", TicketTopic.Idea, TicketPriority.Low),
            ("The shop page is down", "Our customers see an error instead of the shop.", "The page is back. A certificate had run out, and it now renews itself.", TicketTopic.Problem, TicketPriority.Urgent),
            ("Can I change our plan later?", "We start small. Is it possible to move to the larger plan during the year?", "Yes, at any time. You only pay the difference.", TicketTopic.Question, TicketPriority.Normal),
            ("Emails arrive late", "Order confirmations take up to an hour. It used to be a minute.", "Can you send me the time of one late email?", TicketTopic.Problem, TicketPriority.Normal),
            ("Photos look blurry on a phone", "The product photos are sharp on a computer, but not on my phone.", "How large are the photos that you upload?", TicketTopic.Problem, TicketPriority.Normal),
            ("Receipt for a tax office", "We need a receipt with our tax number on it.", "It is attached to your account under Billing.", TicketTopic.Billing, TicketPriority.Low),
            ("Sort the list by last visit", "It would help to see first who has not come for a long time.", "Good idea. I added your vote to it.", TicketTopic.Idea, TicketPriority.Low),
        ];

        const int count = 140;
        for (var index = 0; index < count; index++)
        {
            // About two a day. The newest is half an hour old.
            var age = TimeSpan.FromHours(0.5 + ((count - 1 - index) * 10.5) + (random.NextDouble() * 6));
            var created = now - age;
            var request = requests[index * 5 % requests.Length];
            var allowed = ResponseTimes.Of(request.Priority);

            // Everything is solved after a few days, except for a handful of stubborn ones.
            var solvedAfter = allowed * (0.15 + (random.NextDouble() * 1.05));
            var status = age > solvedAfter && index % 23 != 4 && index < count - 13 ? TicketStatus.Solved
                : index >= count - 5 ? TicketStatus.New
                : index % 2 == 0 ? TicketStatus.InProgress : TicketStatus.Waiting;
            if (age > TimeSpan.FromDays(12))
            {
                status = TicketStatus.Solved;
            }

            var assignee = status == TicketStatus.New ? null : team[index % team.Count];
            var customer = customers[random.Next(customers.Count)];
            var ticket = new Ticket
            {
                Subject = request.Subject,
                Description = request.Description,
                Topic = request.Topic,
                Priority = request.Priority,
                Customer = customer,
                Assignee = assignee,
                Status = status,
                CreatedAt = created,
                DueAt = created + allowed,
                SolvedAt = status == TicketStatus.Solved ? created + solvedAfter : null,
            };
            if (status is TicketStatus.Waiting or TicketStatus.Solved)
            {
                var wait = (status == TicketStatus.Solved ? solvedAfter : age) * 0.5;
                ticket.Replies.Add(new Reply { Author = assignee!.Name, Text = request.Answer, SentAt = created + wait });
                if (status == TicketStatus.Solved && index % 3 != 0)
                {
                    ticket.Replies.Add(new Reply { Author = customer.Name, Text = "Thank you, that helped.", SentAt = created + (wait * 1.8) });
                }
            }

            db.Add(ticket);
        }

        db.AddRange(team);
        db.AddRange(customers);
        await db.SaveChangesAsync();

        db.Add(new SampleClock
        {
            Now = now,
            LastTicket = await db.Tickets.MaxAsync(x => x.Id),
            LastReply = await db.Set<Reply>().MaxAsync(x => x.Id),
        });
        await db.SaveChangesAsync();
    }
}
