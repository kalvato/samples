using System.Globalization;
using System.Text;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;
using StockRoom.Data;

namespace StockRoom.Admin;

public sealed class ProductResource : Resource<Product>
{
    public override void Configure(ResourceBuilder<Product> r)
    {
        r.Menu("Stock", order: 1).Icon("package");
        r.MenuBadge(p => p.IsForSale && p.Spare <= 0, Tone.Warning);
        r.CanDuplicate();

        r.Table(t => t
            .Column(p => p.Photo).Label("Picture").Image()
            .Column(p => p.Name).Strong().Searchable().Sortable().Description(p => p.Sku)
            .Column(p => p.Sku).Label("SKU").Searchable().Hidden()
            .Column(p => p.Category.Name).Label("Category").Sortable()
            .Column(p => p.Price).Money("EUR").Sortable().Editable()
            .Column(p => p.Stock).Sortable().Editable()
            .Column(p => p.ReorderAt).Label("Reorder at").Sortable().Editable()
            .Column(p => p.Shelf).Sortable()
            .Column(p => p.IsForSale).Label("For sale").Editable()
            .Column(p => p.Supplier.Name).Label("Supplier").Hidden()
            .RowTone(row => row.Get<int>("Stock") == 0 ? Tone.Danger : row.Get<int>("Stock") <= row.Get<int>("ReorderAt") ? Tone.Warning : null, p => p.Stock, p => p.ReorderAt)
            .Filter(p => p.Category)
            .Filter(p => p.Supplier)
            .Filter(p => p.Price)
            .Filter(p => p.IsForSale, "For sale")
            .Tab("All")
            .Tab("Running low", _ => p => p.Stock > 0 && p.Spare <= 0, "trending-down", Tone.Warning)
            .Tab("Sold out", _ => p => p.Stock == 0, "package-x", Tone.Danger)
            .Cards()
            .DefaultSort(p => p.Name));

        r.Form(f => f.Split(
            main => main
                .Field(p => p.Name).FullWidth()
                .Field(p => p.Sku).Label("SKU").Unique()
                .Field(p => p.Category).Select(canCreate: true)
                .Field(p => p.Supplier)
                .Field(p => p.Shelf)
                .Field(p => p.Cost).Money("EUR").Help("What the supplier asks.")
                .Field(p => p.Price).Money("EUR").Check(form => form.Get(p => p.Price) < form.Get(p => p.Cost) ? "This is less than the product costs you." : null)
                .Field(p => p.Stock)
                .Field(p => p.ReorderAt).Label("Reorder at").Help("The product is marked when only this many are left."),
            side => side
                .Field(p => p.Photo).Image(maxMegabytes: 5, folder: "products")
                .Field(p => p.IsForSale).Label("For sale").Toggle()));

        r.View(v => v
            .Section("Product", s => s
                .Entry(p => p.Photo, e => e.Image())
                .Entry(p => p.Sku, e => e.Label("SKU").Copyable())
                .Entry(p => p.Category.Name, e => e.Label("Category"))
                .Entry(p => p.Supplier.Name, e => e.Label("Supplier")), columns: 4)
            .Section("Stock", s => s
                .Entry(p => p.Stock, e => e.Strong())
                .Entry(p => p.ReorderAt)
                .Entry(p => p.Shelf)
                .Entry(p => p.IsForSale, e => e.Label("For sale")), columns: 4)
            .Section("Price", s => s
                .Entry(p => p.Price, e => e.Money("EUR"))
                .Entry(p => p.Cost, e => e.Money("EUR")), columns: 4));

        r.Relation(p => p.Movements, movements => movements.ReadOnly().Label("Movement").Table(MovementResource.Columns));

        // Writes down every new amount, wherever it comes from: the list, the form, a button or a file.
        r.AfterSave(async change =>
        {
            var before = change.IsNew ? 0 : change.Original(p => p.Stock);
            var now = change.Get(p => p.Stock);
            if (now == before)
            {
                return;
            }

            var reason = change.Context.Get<StockReason>();
            var db = change.Context.Get<StockDb>();
            db.Add(new Movement
            {
                ProductId = int.Parse(change.Key!, CultureInfo.InvariantCulture),
                At = DateTimeOffset.UtcNow,
                Kind = reason.Kind,
                Change = now - before,
                Stock = now,
                By = change.Context.UserName,
                Note = reason.Note,
            });
            await db.SaveChangesAsync();
        });

        AddButtons(r);
    }

    private static void AddButtons(ResourceBuilder<Product> r)
    {
        r.Action<DeliveryInput>("Receive", a => a
            .Icon("package-plus")
            .Form(f => f
                .Field(d => d.Amount).Help("How many came in.")
                .Field(d => d.Note).Placeholder("The number of the delivery note"))
            .Run(async (run, input) =>
            {
                var reason = run.Get<StockReason>();
                (reason.Kind, reason.Note) = (MovementKind.Delivery, input.Note);
                foreach (var product in run.Records)
                {
                    await product.UpdateAsync(p => p.Set(x => x.Stock, p.Get(x => x.Stock) + input.Amount));
                }
            }));

        r.Action<TakeOutInput>("Take out", a => a
            .Icon("package-minus")
            .When(_ => p => p.Stock > 0)
            .Form(f => f
                .Field(d => d.Reason).Buttons()
                .Field(d => d.Amount)
                .Field(d => d.Note).FullWidth())
            .Run(async (run, input) =>
            {
                if (run.Records.FirstOrDefault(p => p.Get(x => x.Stock) < input.Amount) is { } tooFew)
                {
                    return ActionResult.Warning($"There are only {tooFew.Get(p => p.Stock)} of {tooFew.Get(p => p.Name)}. Nothing was changed.");
                }

                var reason = run.Get<StockReason>();
                (reason.Kind, reason.Note) = (input.Reason == TakeOutReason.Sale ? MovementKind.Sale : MovementKind.Damaged, input.Note);
                foreach (var product in run.Records)
                {
                    await product.UpdateAsync(p => p.Set(x => x.Stock, p.Get(x => x.Stock) - input.Amount));
                }

                return ActionResult.Success("The amount is changed.");
            }));

        r.Action<PriceInput>("Change prices", a => a
            .Icon("percent")
            .On(ActionPlace.Bulk)
            .Form(f => f.Field(d => d.Percent).Suffix("%").Help("For example 5, or -10 for a sale."))
            .Run(async (run, input) =>
            {
                foreach (var product in run.Records)
                {
                    await product.UpdateAsync(p => p.Set(x => x.Price, Math.Round(p.Get(x => x.Price) * (1 + (input.Percent / 100)), 2)));
                }
            }));

        r.Action("Order list", a => a
            .Icon("clipboard-list")
            .On(ActionPlace.List)
            .Run(async run =>
            {
                var low = await run.Get<StockDb>().Products.AsNoTracking().Include(p => p.Supplier)
                    .Where(p => p.IsForSale && p.Spare <= 0).OrderBy(p => p.Supplier.Name).ThenBy(p => p.Name).ToListAsync();
                if (low.Count == 0)
                {
                    return ActionResult.Success("There is enough of everything.");
                }

                var text = new StringBuilder();
                foreach (var group in low.GroupBy(p => p.SupplierId))
                {
                    var supplier = group.First().Supplier;
                    text.AppendLine($"{supplier.Name}, {supplier.Email}, {supplier.DeliveryDays} days");
                    foreach (var product in group)
                    {
                        text.AppendLine($"[ ] {Math.Max((product.ReorderAt * 3) - product.Stock, 1)} x {product.Name} ({product.Sku}), {product.Stock} left");
                    }

                    text.AppendLine();
                }

                return ActionResult.Download("order-list.txt", "text/plain", Encoding.UTF8.GetBytes(text.ToString()));
            }));
    }
}
