using CustomerPortal.Data;
using Kalvato;
using Kalvato.Dashboards;
using Kalvato.Resources;

namespace CustomerPortal.Portal;

/// <summary>
/// What a customer sees. The panel only shows records of the open company, in lists, links, choices, totals and files.
/// Budgets and notes of the studio are locked, and the history is off, because it tells what the studio changed.
/// </summary>
public static class PortalPanel
{
    public static void Configure(PanelBuilder panel)
    {
        panel.BrandName = "Studio North";
        panel.BrandColor = "#0f766e";
        panel.UseTenants<Customer>(ctx => c => c.Users.Any(u => u.UserId == ctx.UserId), t => t
            .Name("Company")
            .Title(c => c.Name)
            .Owner<Request>(r => r.Customer));
        panel.AddResource<PortalProjects>().AddResource<PortalRequests>().AddResource<PortalInvoices>();
        panel.AddDashboard<PortalDashboard>();
    }

    /// <summary>Customers look, and change nothing.</summary>
    internal static void OnlyLook<T>(this ResourceBuilder<T> r) where T : class
    {
        foreach (var ability in new[] { Ability.Create, Ability.Update, Ability.Delete, Ability.Import })
        {
            r.Allow(ability, _ => false);
        }

        r.WithoutHistory();
    }

    /// <summary>The history shows every value that changed, also those that are not on the page.</summary>
    internal static void WithoutHistory<T>(this ResourceBuilder<T> r) where T : class => r.Allow(Ability.History, _ => false);
}

public sealed class PortalProjects : Resource<Project>
{
    public override void Configure(ResourceBuilder<Project> r)
    {
        r.Menu(null, order: 1).Icon("folder-kanban");
        r.OnlyLook();
        r.Restrict(p => p.Budget, _ => false);
        r.Restrict(p => p.InternalNotes, _ => false);
        r.Table(t => t
            .Column(p => p.Name).Strong().Searchable()
            .Column(p => p.Status).Badge()
            .Column(p => p.DueOn).Label("Due").Ago().Sortable()
            .Filter(p => p.Status)
            .DefaultSort(p => p.DueOn, descending: true));

        // Customers never edit a project, but a file only opens where the form says that it is one.
        r.Form(f => f.Field(p => p.Files).Files(20, "projects", ".pdf", ".png", ".jpg", ".zip"));
        r.View(v => v.Section("Project", s => s
            .Entry(p => p.Status, e => e.Badge())
            .Entry(p => p.DueOn, e => e.Label("Due"))
            .Entry(p => p.Summary, e => e.Wrap())
            .Entry(p => p.Files, e => e.Files()), columns: 2));
    }
}

public sealed class PortalRequests : Resource<Request>
{
    public override void Configure(ResourceBuilder<Request> r)
    {
        r.Menu(null, order: 2).Icon("messages-square").Title(x => x.Subject);
        r.Allow(Ability.Delete, _ => false);
        r.Allow(Ability.Import, _ => false);
        r.WithoutHistory();

        // A request can change until the studio has answered it.
        r.AllowWhen(Ability.Update, _ => x => x.Status == RequestStatus.New);

        r.Table(t => t
            .Column(x => x.Subject).Strong().Searchable()
            .Column(x => x.Project!.Name).Label("Project")
            .Column(x => x.SentBy)
            .Column(x => x.Status).Badge()
            .Column(x => x.SentAt).Label("Sent").Ago().Sortable()
            .DefaultSort(x => x.SentAt, descending: true));
        r.Form(f => f
            .Field(x => x.Subject)
            .Field(x => x.Project).Help("Leave it empty for something new.")
            .Field(x => x.Message).LongText()
            .Field(x => x.Attachment).File(10, "requests", ".pdf", ".png", ".jpg", ".zip"));
        r.View(v => v
            .Section("Request", s => s
                .Entry(x => x.Status, e => e.Badge())
                .Entry(x => x.Project!.Name, e => e.Label("Project"))
                .Entry(x => x.SentAt, e => e.Label("Sent").DateTime()), columns: 3)
            .Section("Text", s => s
                .Entry(x => x.Message, e => e.Wrap())
                .Entry(x => x.Attachment, e => e.File())
                .Entry(x => x.Answer, e => e.Wrap()), columns: 1));

        r.BeforeSave(change =>
        {
            if (change.IsNew)
            {
                change.Set(x => x.SentAt, DateTimeOffset.UtcNow);
                change.Set(x => x.SentBy, change.Context.UserName);
                change.Set(x => x.SentById, change.Context.UserId);
            }

            return Task.CompletedTask;
        });
    }
}

public sealed class PortalInvoices : Resource<Invoice>
{
    public override void Configure(ResourceBuilder<Invoice> r)
    {
        r.Menu(null, order: 3).Icon("receipt").Title(i => i.Number);
        r.OnlyLook();
        r.Table(t => t
            .Column(i => i.Number).Strong().Searchable()
            .Column(i => i.Description)
            .Column(i => i.Status).Badge()
            .Column(i => i.IssuedOn).Label("Date").Sortable()
            .Column(i => i.DueOn).Label("Due").Sortable()
            .Column(i => i.Amount).Money("EUR").Sortable().Total()
            .Filter(i => i.Status)
            .DefaultSort(i => i.IssuedOn, descending: true));
        r.View(v => v.Section("Invoice", s => s
            .Entry(i => i.Description)
            .Entry(i => i.Amount, e => e.Money("EUR"))
            .Entry(i => i.Status, e => e.Badge())
            .Entry(i => i.IssuedOn, e => e.Label("Date"))
            .Entry(i => i.DueOn, e => e.Label("Due")), columns: 3));
    }
}

public sealed class PortalDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Welcome")
        .Number<Project>("Waiting for you", w => w.Where(p => p.Status == ProjectStatus.Waiting).Icon("message-circle-question").Link("Open the projects", "projects"))
        .Number<Project>("In progress", w => w.Where(p => p.Status == ProjectStatus.InProgress).Icon("loader").Link("Open the projects", "projects"))
        .Number<Invoice>("To pay", w => w.Where(i => i.Status == InvoiceStatus.Open).Sum(i => i.Amount).Money("EUR").Icon("receipt").Link("Open the invoices", "invoices"))
        .Table<Project>("Your projects", t => t
            .Column(p => p.Name).Column(p => p.Status).Badge().Column(p => p.DueOn).Label("Due").Ago()
            .DefaultSort(p => p.DueOn), w => w.Where(p => p.Status != ProjectStatus.Done).Rows(5))
        .Table<Request>("Your last requests", t => t
            .Column(r => r.Subject).Column(r => r.Status).Badge().Column(r => r.SentAt).Label("Sent").Ago()
            .DefaultSort(r => r.SentAt, descending: true), w => w.Rows(5));
}
