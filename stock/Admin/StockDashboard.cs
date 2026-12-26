using Kalvato.Dashboards;
using Microsoft.EntityFrameworkCore;
using StockRoom.Data;

namespace StockRoom.Admin;

public sealed class StockDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Period(30)
        .Number("Value of the stock", async w => await w.Context.Get<StockDb>().Products.SumAsync(p => p.Cost * p.Stock), w => w.Money("EUR").Icon("banknote"))
        .Number<Product>("Products for sale", w => w.Where(p => p.IsForSale).Icon("package"))
        .Number<Product>("Running low", w => w.Where(p => p.Stock > 0 && p.Spare <= 0).Icon("trending-down").Link("Open the list", "products?tab=running-low"))
        .Number<Product>("Sold out", w => w.Where(p => p.Stock == 0).Icon("package-x").Link("Open the list", "products?tab=sold-out"))
        .Chart<Movement>("Movements by day", w => w.On(m => m.At).Series(m => m.Kind).Bar())
        .Chart<Product>("Pieces by category", w => w.Sum(p => p.Stock).By(p => p.Category.Name).Bar())
        .Feed<Movement>("Latest deliveries", m => m.At, t => t.Column(m => m.Change).Label("Pieces"), w => w.Where(m => m.Kind == MovementKind.Delivery).Rows(6).Span(2))
        .Table<Product>("Order these next", t => t
            .Column(p => p.Name).Column(p => p.Supplier.Name).Label("Supplier").Column(p => p.Stock).Column(p => p.ReorderAt).Label("Reorder at")
            .DefaultSort(p => p.Stock), w => w.Where(p => p.IsForSale && p.Spare <= 0).Rows(6));
}
