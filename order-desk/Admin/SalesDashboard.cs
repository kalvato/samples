using Kalvato.Dashboards;
using OrderDesk.Data;

namespace OrderDesk.Admin;

public sealed class SalesDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Period(30)
        .Number<Order>("Revenue", w => w.Sum(o => o.Total).Where(o => o.Status != OrderStatus.Cancelled).On(o => o.PlacedAt).Money("EUR").Icon("banknote"))
        .Number<Order>("Orders", w => w.On(o => o.PlacedAt).Icon("shopping-cart"))
        .Number<Order>("To pack", w => w.Where(o => o.Status == OrderStatus.Paid).Icon("package").Link("Open the list", "orders?tab=to-pack"))
        .Number<Order>("To ship", w => w.Where(o => o.Status == OrderStatus.Packed).Icon("truck").Link("Open the list", "orders?tab=to-ship"))
        .Chart<Order>("Revenue over time", w => w.Sum(o => o.Total).Where(o => o.Status != OrderStatus.Cancelled).On(o => o.PlacedAt).Money("EUR"))
        .Chart<Order>("Orders by step", w => w.On(o => o.PlacedAt).By(o => o.Status).Bar())
        .Table<Order>("Waiting for payment", t => t
            .Column(o => o.Number).Column(o => o.Customer.Name).Label("Customer").Column(o => o.PlacedAt).Label("Placed").Ago()
            .Column(o => o.PaidAmount).Label("Paid").Money("EUR").Column(o => o.Total).Money("EUR")
            .DefaultSort(o => o.PlacedAt), w => w.Where(o => o.Status == OrderStatus.New).Rows(6))
        .Chart<Order>("Best customers", w => w.Sum(o => o.Total).By(o => o.Customer.Name, 6).On(o => o.PlacedAt).Money("EUR"));
}
