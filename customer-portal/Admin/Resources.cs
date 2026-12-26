using System.ComponentModel.DataAnnotations;
using CustomerPortal.Data;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;

namespace CustomerPortal.Admin;

// What the studio sees: the work for all customers, with budgets and notes.

public sealed class ProjectResource : Resource<Project>
{
    public override void Configure(ResourceBuilder<Project> r)
    {
        r.Menu(null, order: 1).Icon("folder-kanban");
        r.Table(t => t
            .Column(p => p.Name).Strong().Searchable().Sortable()
            .Column(p => p.Customer.Name).Label("Customer").Searchable().Sortable()
            .Column(p => p.Status).Badge().Sortable()
            .Column(p => p.DueOn).Label("Due").Ago().Sortable()
            .Column(p => p.Budget).Money("EUR").Sortable().Total()
            .Filter(p => p.Status)
            .Filter(p => p.Customer)
            .Tab("Open", _ => p => p.Status != ProjectStatus.Done)
            .Tab("Done", _ => p => p.Status == ProjectStatus.Done, "check", Tone.Success)
            .Board(p => p.Status)
            .DefaultSort(p => p.DueOn));
        r.Form(f => f
            .Section("Customers see this", s => s
                .Field(p => p.Name)
                .Field(p => p.Customer)
                .Field(p => p.Status)
                .Field(p => p.DueOn).Label("Due")
                .Field(p => p.Summary).LongText()
                .Field(p => p.Files).Files(20, "projects", ".pdf", ".png", ".jpg", ".zip").Items(max: 20))
            .Section("Only for the studio", s => s
                .Field(p => p.Budget).Money("EUR")
                .Field(p => p.InternalNotes).LongText()));
    }
}

/// <summary>What the button "Answer" asks for.</summary>
public sealed class AnswerInput
{
    [Required, MaxLength(2000)]
    public string Answer { get; set; } = "";
}

public sealed class RequestResource : Resource<Request>
{
    public override void Configure(ResourceBuilder<Request> r)
    {
        r.Menu(null, order: 2).Icon("messages-square").Title(x => x.Subject);
        r.MenuBadge(x => x.Status == RequestStatus.New, Tone.Warning);

        // Requests come from the portal. The studio answers them.
        r.Allow(Ability.Create, _ => false);
        r.Allow(Ability.Update, _ => false);

        r.Table(t => t
            .Column(x => x.Subject).Strong().Searchable()
            .Column(x => x.Customer.Name).Label("Customer").Sortable()
            .Column(x => x.Project!.Name).Label("Project")
            .Column(x => x.SentBy)
            .Column(x => x.Status).Badge()
            .Column(x => x.SentAt).Label("Sent").Ago().Sortable()
            .Filter(x => x.Customer)
            .Tab("New", _ => x => x.Status == RequestStatus.New, "inbox", Tone.Warning)
            .Tab("All")
            .DefaultSort(x => x.SentAt, descending: true));

        // Nobody edits a request here, but a file only opens where the form says that it is one.
        r.Form(f => f.Field(x => x.Attachment).File(10, "requests", ".pdf", ".png", ".jpg", ".zip"));
        r.View(v => v
            .Section("Request", s => s
                .Entry(x => x.Customer.Name, e => e.Label("Customer"))
                .Entry(x => x.Project!.Name, e => e.Label("Project"))
                .Entry(x => x.Status, e => e.Badge())
                .Entry(x => x.SentBy)
                .Entry(x => x.SentAt, e => e.Label("Sent").DateTime())
                .Entry(x => x.Attachment, e => e.File()), columns: 3)
            .Section("Text", s => s
                .Entry(x => x.Message, e => e.Wrap())
                .Entry(x => x.Answer, e => e.Wrap()), columns: 1));

        r.Action<AnswerInput>("Answer", a => a
            .Icon("reply")
            .On(ActionPlace.Row | ActionPlace.Page)
            .Form(f => f.Field(i => i.Answer).LongText().FullWidth())
            .Run(async (run, input) =>
            {
                var request = run.Records[0];
                await request.UpdateAsync(x =>
                {
                    x.Set(q => q.Answer, input.Answer);
                    x.Set(q => q.Status, RequestStatus.Answered);
                });

                // Whoever sent the request finds the answer behind the bell of the portal.
                if (request.Get(q => q.SentById) is { } person)
                {
                    await run.Get<IKalvatoNotifier>().SendAsync(
                        person,
                        new($"Studio North answered: {request.Get(q => q.Subject)}", input.Answer, Link: $"/portal/~{request.Get(q => q.CustomerId)}/requests/{request.Key}", Icon: "reply"),
                        panel: "portal");
                }

                return ActionResult.Success("The customer sees the answer in the portal.");
            }));
    }
}

public sealed class InvoiceResource : Resource<Invoice>
{
    public override void Configure(ResourceBuilder<Invoice> r)
    {
        r.Menu(null, order: 3).Icon("receipt").Title(i => i.Number);
        r.Table(t => t
            .Column(i => i.Number).Strong().Searchable().Sortable()
            .Column(i => i.Customer.Name).Label("Customer").Searchable().Sortable()
            .Column(i => i.Description)
            .Column(i => i.Status).Badge()
            .Column(i => i.DueOn).Label("Due").Ago().Sortable()
            .Column(i => i.Amount).Money("EUR").Sortable().Total()
            .Filter(i => i.Status)
            .Filter(i => i.Customer)
            .Tab("Open", _ => i => i.Status == InvoiceStatus.Open, "clock", Tone.Info)
            .Tab("All")
            .DefaultSort(i => i.DueOn));
        r.Form(f => f
            .Field(i => i.Number).Unique()
            .Field(i => i.Customer)
            .Field(i => i.Description).FullWidth()
            .Field(i => i.Amount).Money("EUR")
            .Field(i => i.Status)
            .Field(i => i.IssuedOn).Label("Date").Default(_ => DateOnly.FromDateTime(DateTime.UtcNow))
            .Field(i => i.DueOn).Label("Due").Default(_ => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30)));
        r.Action("Mark as paid", a => a
            .Icon("check")
            .When(_ => i => i.Status == InvoiceStatus.Open)
            .Run(async run =>
            {
                foreach (var invoice in run.Records)
                {
                    await invoice.UpdateAsync(x => x.Set(i => i.Status, InvoiceStatus.Paid));
                }
            }));
    }
}

public sealed class CustomerResource : Resource<Customer>
{
    public override void Configure(ResourceBuilder<Customer> r)
    {
        r.Menu(null, order: 4).Icon("building-2");
        r.Table(t => t
            .Column(c => c.Name).Strong().Searchable().Sortable()
            .Column(c => c.City).Sortable()
            .Column(c => c.Projects.Count).Label("Projects")
            .Column(c => c.Users.Count).Label("People in the portal")
            .DefaultSort(c => c.Name));
        r.Form(f => f
            .Field(c => c.Name).Unique()
            .Field(c => c.City)
            .Repeater(c => c.Users, users => users.Field(u => u.Name).Field(u => u.UserId).Label("User")).Label("People in the portal"));
        r.Relation(c => c.Projects);
    }
}
