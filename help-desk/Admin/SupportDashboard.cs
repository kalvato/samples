using HelpDesk.Data;
using Kalvato.Dashboards;

namespace HelpDesk.Admin;

public sealed class SupportDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Period(30)
        .Number<Ticket>("Open", w => w.Where(t => t.Status != TicketStatus.Solved).Icon("inbox").Link("Open the board", "tickets"))
        .Number<Ticket>("Overdue", w => w.Where(_ => t => t.Status != TicketStatus.Solved && t.DueAt < DateTimeOffset.UtcNow).Icon("flame").Link("Open the list", "tickets?view=table&tab=overdue"))
        .Number<Ticket>("New tickets", w => w.On(t => t.CreatedAt).LowerIsBetter().Icon("life-buoy"))
        .Number<Ticket>("Solved", w => w.Where(t => t.Status == TicketStatus.Solved).On(t => t.SolvedAt).Icon("circle-check"))
        .Chart<Ticket>("New tickets by topic", w => w.On(t => t.CreatedAt).Series(t => t.Topic).Bar())
        .Chart<Ticket>("Solved by", w => w.Where(t => t.Status == TicketStatus.Solved).On(t => t.SolvedAt).By(t => t.Assignee!.Name))
        .Table<Ticket>("Due first", t => t
            .Column(x => x.Subject).Column(x => x.Priority).Badge().Column(x => x.DueAt).Label("Due").Ago()
            .DefaultSort(x => x.DueAt), w => w.Where(t => t.Status != TicketStatus.Solved).Rows(6))
        .Feed<Ticket>("Latest tickets", t => t.CreatedAt, t => t
            .Column(x => x.Customer.Name).Label("Customer").Column(x => x.Status).Badge(), w => w.Rows(5).Span(2));
}
