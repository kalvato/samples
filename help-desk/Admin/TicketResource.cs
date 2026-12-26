using System.ComponentModel.DataAnnotations;
using System.Globalization;
using HelpDesk.Data;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Admin;

public sealed class TicketResource : Resource<Ticket>
{
    public override void Configure(ResourceBuilder<Ticket> r)
    {
        r.Icon("life-buoy").Menu(null, order: 1).Title(t => t.Subject);
        r.MenuBadge(t => t.Status == TicketStatus.New, Tone.Warning);

        // Notes for the team. The customer does not see them.
        r.Comments();

        r.Table(t => t
            // Opens as a board. Dragging a card changes the status, because the status is in the form.
            .Board(x => x.Status, first: true)
            .Column(x => x.Subject).Strong().Searchable()
            .Column(x => x.Customer.Name).Label("Customer").Searchable().Sortable()
            .Column(x => x.Priority).Badge().Sortable()
            .Column(x => x.Status).Badge().Sortable()
            .Column(x => x.Assignee!.Name).Label("Assignee").Sortable()
            .Column(x => x.DueAt).Label("Due").Ago().Sortable()
            .Column(x => x.CreatedAt).Label("Created").Sortable().Hidden()
            .Filter(x => x.Assignee)
            .Filter(x => x.Priority)
            .Filter(x => x.Topic)
            .Filter(x => x.Customer)
            .Filter(x => x.CreatedAt, "Created")
            .Tab("All")
            .Tab("Mine", ctx => x => x.Assignee!.UserId == ctx.UserId && x.Status != TicketStatus.Solved, "user-check", Tone.Primary)
            .Tab("Nobody yet", _ => x => x.AssigneeId == null && x.Status != TicketStatus.Solved, "user-plus", Tone.Warning)
            .Tab("Overdue", _ => x => x.Status != TicketStatus.Solved && x.DueAt < DateTimeOffset.UtcNow, "flame", Tone.Danger)
            .DefaultSort(x => x.CreatedAt, descending: true));

        r.Form(f => f
            .Field(x => x.Subject).FullWidth()
            .Field(x => x.Description).LongText()
            .Field(x => x.Customer).Select(canCreate: true)
            .Field(x => x.Assignee)
            .Field(x => x.Priority).Buttons()
            .Field(x => x.Topic).Buttons()
            .Field(x => x.Status).OnlyOnEdit());

        r.View(v => v
            .Section("Request", s => s
                .Entry(x => x.Description, e => e.Wrap()), columns: 1)
            .Section("Details", s => s
                .Entry(x => x.Status, e => e.Badge())
                .Entry(x => x.Priority, e => e.Badge())
                .Entry(x => x.Topic)
                .Entry(x => x.Assignee!.Name, e => e.Label("Assignee"))
                .Entry(x => x.CreatedAt, e => e.Label("Created"))
                .Entry(x => x.DueAt, e => e.Label("Due").DateTime())
                .Entry(x => x.SolvedAt, e => e.Label("Solved")), columns: 4)
            .Section("Customer", s => s
                .Entry(x => x.Customer.Name, e => e.Label("Name"))
                .Entry(x => x.Customer.Company, e => e.Label("Company"))
                .Entry(x => x.Customer.Email, e => e.Label("Email")), columns: 4));

        r.Relation(x => x.Replies, replies => replies.ReadOnly().Table(t => t
            .Column(x => x.SentAt).Label("Sent")
            .Column(x => x.Author)
            .Column(x => x.Text).Wrap()
            .DefaultSort(x => x.SentAt)
            .Empty("Nobody has answered yet.")));

        // Runs for the form, the buttons and the board alike.
        r.BeforeSave(change =>
        {
            if (change.IsNew)
            {
                change.Set(x => x.CreatedAt, DateTimeOffset.UtcNow);
            }

            if (change.IsNew || change.HasChanged(x => x.Priority))
            {
                change.Set(x => x.DueAt, change.Get(x => x.CreatedAt) + ResponseTimes.Of(change.Get(x => x.Priority)));
            }

            if (change.HasChanged(x => x.Status))
            {
                change.Set(x => x.SolvedAt, change.Get(x => x.Status) == TicketStatus.Solved ? DateTimeOffset.UtcNow : (DateTimeOffset?)null);
            }

            return Task.CompletedTask;
        });

        r.Action<ReplyInput>("Reply", a => a
            .Icon("reply")
            .On(ActionPlace.Row | ActionPlace.Page)
            .When(_ => x => x.Status != TicketStatus.Solved)
            .Form(f => f
                .Field(i => i.Text).LongText()
                .Field(i => i.Then).Buttons().FullWidth())
            .Run(async (run, input) =>
            {
                // This saves the reply. Send your email to the customer from here too.
                var ticket = run.Records[0];
                var db = run.Get<HelpDeskDb>();
                db.Add(new Reply
                {
                    TicketId = int.Parse(ticket.Key, CultureInfo.InvariantCulture),
                    Author = run.Context.UserName ?? "Support",
                    Text = input.Text,
                    SentAt = DateTimeOffset.UtcNow,
                });
                await db.SaveChangesAsync();
                await ticket.UpdateAsync(x => x.Set(y => y.Status, input.Then == AfterReply.Solve ? TicketStatus.Solved : TicketStatus.Waiting));
                return ActionResult.Success("The reply is saved.");
            }));

        r.Action("Assign to me", a => a
            .Icon("user-check")
            .When(ctx => x => x.Status != TicketStatus.Solved && (x.AssigneeId == null || x.Assignee!.UserId != ctx.UserId))
            .Run(async run =>
            {
                var userId = run.Context.UserId;
                var me = await run.Get<HelpDeskDb>().TeamMembers.Where(m => m.UserId == userId).Select(m => (int?)m.Id).FirstOrDefaultAsync();
                if (me is null)
                {
                    return ActionResult.Warning("You are not in the team yet. Add yourself under Team.");
                }

                foreach (var ticket in run.Records)
                {
                    await ticket.UpdateAsync(x =>
                    {
                        x.Set(y => y.AssigneeId, me);
                        if (x.Get(y => y.Status) == TicketStatus.New)
                        {
                            x.Set(y => y.Status, TicketStatus.InProgress);
                        }
                    });
                }

                return ActionResult.Success("It is yours now.");
            }));

        r.Action("Solve", a => a
            .Icon("circle-check")
            .When(_ => x => x.Status != TicketStatus.Solved)
            .Run(run => MoveAsync(run, TicketStatus.Solved)));

        r.Action("Open again", a => a
            .Icon("rotate-ccw")
            .When(_ => x => x.Status == TicketStatus.Solved)
            .Run(run => MoveAsync(run, TicketStatus.InProgress)));
    }

    private static async Task MoveAsync(ActionRun<Ticket> run, TicketStatus status)
    {
        foreach (var ticket in run.Records)
        {
            await ticket.UpdateAsync(x => x.Set(y => y.Status, status));
        }
    }
}

/// <summary>What the button "Reply" asks for.</summary>
public sealed class ReplyInput
{
    [Required, MaxLength(4000)]
    public string Text { get; set; } = "";

    public AfterReply Then { get; set; }
}

public enum AfterReply
{
    [Choice(Label = "Wait for the customer")]
    Wait,

    [Choice(Label = "Solve the ticket")]
    Solve,
}
