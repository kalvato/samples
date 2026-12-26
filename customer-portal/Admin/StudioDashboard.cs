using CustomerPortal.Data;
using Kalvato.Dashboards;

namespace CustomerPortal.Admin;

public sealed class StudioDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Number<Request>("New requests", w => w.Where(r => r.Status == RequestStatus.New).Icon("inbox").Link("Open the list", "requests?tab=new"))
        .Number<Project>("Waiting for customers", w => w.Where(p => p.Status == ProjectStatus.Waiting).Icon("message-circle-question").Link("Open the board", "projects?view=board"))
        .Number<Invoice>("Open invoices", w => w.Where(i => i.Status == InvoiceStatus.Open).Sum(i => i.Amount).Money("EUR").Icon("receipt").Link("Open the list", "invoices?tab=open"))
        .Table<Project>("Due next", t => t
            .Column(p => p.Name).Column(p => p.Customer.Name).Label("Customer").Column(p => p.DueOn).Label("Due").Ago()
            .DefaultSort(p => p.DueOn), w => w.Where(p => p.Status != ProjectStatus.Done).Rows(6))
        .Chart<Project>("Budget by customer", w => w.Where(p => p.Status != ProjectStatus.Done).By(p => p.Customer.Name).Sum(p => p.Budget).Bar());
}
