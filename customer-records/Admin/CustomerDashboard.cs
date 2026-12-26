using CustomerRecords.Data;
using Kalvato.Dashboards;

namespace CustomerRecords.Admin;

public sealed class CustomerDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Period(30)
        .Number<Customer>("Active customers", w => w.Where(c => c.Stage == Stage.Active).Icon("building-2"))
        .Number<Customer>("Leads", w => w.Where(c => c.Stage == Stage.Lead).Icon("sprout").Link("Open the list", "customers?tab=leads"))
        .Number<Customer>("To contact", w => w.Where(_ =>
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            return c => c.NextContactOn <= today;
        }).Icon("phone").Link("Open the list", "customers?tab=to-contact"))
        .Number<Conversation>("Conversations", w => w.On(c => c.At).Icon("messages-square"))
        .Feed<Conversation>("Latest conversations", c => c.At, t => t.Column(c => c.Kind).Badge().Column(c => c.Summary), w => w.Rows(5).Span(2))
        .Chart<Conversation>("Conversations by day", w => w.On(c => c.At).Series(c => c.Kind).Bar())
        .Chart<Customer>("Customers by country", w => w.By(c => c.Country, 6).Bar())
        .Chart<Customer>("Who looks after whom", w => w.By(c => c.Owner!.Name).Bar());
}
