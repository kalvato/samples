using System.Globalization;
using System.Text;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;
using OrderDesk.Data;

namespace OrderDesk.Admin;

public sealed class OrderResource : Resource<Order>
{
    public override void Configure(ResourceBuilder<Order> r)
    {
        r.Menu("Sales", order: 1).Icon("shopping-cart").Title(o => o.Number);
        r.MenuBadge(o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Packed, Tone.Info);
        r.Comments();

        // An order can change until it is paid. The buttons for the steps still work after that.
        r.AllowWhen(Ability.Update, _ => o => o.Status == OrderStatus.New);
        r.AllowWhen(Ability.Delete, _ => o => o.Status == OrderStatus.New && o.PaidAmount == 0);

        r.Table(t => t
            .Column(o => o.Number).Strong().Searchable().Sortable()
            .Column(o => o.Customer.Name).Label("Customer").Searchable().Sortable().Description(o => o.Customer.City)
            .Column(o => o.Status).Badge().Sortable()
            .Column(o => o.PlacedAt).Label("Placed").Sortable()
            .Column(o => o.ShippingMethod).Label("Shipping")
            .Column(o => o.Total).Money("EUR").Sortable().Total()
            .Column(o => o.PaidAmount).Label("Paid").Money("EUR").Sortable().Total()
            .Column(o => o.TrackingNumber).Label("Tracking").Searchable().Copyable().Hidden()
            .Filter(o => o.Status)
            .Filter(o => o.Customer)
            .Filter(o => o.PlacedAt, "Placed")
            .Filter(o => o.ShippingMethod, "Shipping")
            .Filter("Partly paid", _ => o => o.Status == OrderStatus.New && o.PaidAmount > 0)
            .Tab("All")
            .Tab("To pay", _ => o => o.Status == OrderStatus.New, "clock", Tone.Warning)
            .Tab("To pack", _ => o => o.Status == OrderStatus.Paid, "credit-card", Tone.Info)
            .Tab("To ship", _ => o => o.Status == OrderStatus.Packed, "package-check", Tone.Info)
            .Tab("On the way", _ => o => o.Status == OrderStatus.Shipped, "truck", Tone.Primary)
            .DefaultSort(o => o.PlacedAt, descending: true));

        r.Form(f => f
            .Section("Order", s => s
                .Field(o => o.Customer).Select(canCreate: true)
                .Field(o => o.PlacedAt).Label("Placed").Default(_ => DateTimeOffset.UtcNow)
                .Field(o => o.ShippingMethod).Buttons().OnChange(form => form.Set(o => o.ShippingCost, ShippingCosts.Of(form.Get(o => o.ShippingMethod))))
                .Field(o => o.ShippingCost).Money("EUR").Default(ShippingCosts.Of(ShippingMethod.Standard))
                .Field(o => o.Notes).LongText())
            .Section("Items", s => s
                .Repeater(o => o.Lines, line => line
                    .Field(l => l.Product)
                        .Options<Product>(_ => p => p.IsForSale)
                        .OnChange(async form =>
                        {
                            // A line starts with the price of today, and keeps it when the product gets a new one.
                            var id = form.Get(l => l.ProductId);
                            form.Set(l => l.UnitPrice, await form.Context.Get<OrderDeskDb>().Products.Where(p => p.Id == id).Select(p => p.Price).FirstOrDefaultAsync());
                        })
                    .Field(l => l.Quantity).Default(1)
                    .Field(l => l.UnitPrice).Money("EUR"))
                .Items(min: 1), columns: 1));

        r.View(v => v
            .Section("Order", s => s
                .Entry(o => o.Status, e => e.Badge())
                .Entry(o => o.PlacedAt)
                .Entry(o => o.Customer.Name, e => e.Label("Customer"))
                .Entry(o => o.Notes))
            .Section("Payment", s => s
                .Entry(o => o.Subtotal, e => e.Money("EUR"))
                .Entry(o => o.ShippingCost, e => e.Money("EUR"))
                .Entry(o => o.Total, e => e.Money("EUR").Strong())
                .Entry(o => o.PaidAmount, e => e.Money("EUR")), columns: 4)
            .Section("Shipping", s => s
                .Entry(o => o.ShippingMethod)
                .Entry(o => o.Customer.Address, e => e.Label("Address"))
                .Entry(o => o.Customer.City, e => e.Label("City"))
                .Entry(o => o.Carrier)
                .Entry(o => o.TrackingNumber, e => e.Copyable())
                .Entry(o => o.ShippedAt)
                .Entry(o => o.DeliveredAt), columns: 4));

        r.Relation(o => o.Lines, AddLines);
        r.Relation(o => o.Payments, payments => payments.ReadOnly().Table(t => t
            .Column(p => p.ReceivedAt)
            .Column(p => p.Method)
            .Column(p => p.Reference)
            .Column(p => p.Amount).Money("EUR").Total()
            .Empty("Nothing paid yet.")));

        r.BeforeSave(async change =>
        {
            if (change.IsNew)
            {
                var lastId = await change.Context.Get<OrderDeskDb>().Orders.MaxAsync(o => (int?)o.Id) ?? 0;
                change.Set(o => o.Number, $"SO-{lastId + 1001}");
            }
        });

        // The totals always follow the lines. This runs in the transaction of the change.
        r.AfterSave(async change =>
        {
            if (!await Totals.UpdateAsync(change.Context.Get<OrderDeskDb>(), int.Parse(change.Key!, CultureInfo.InvariantCulture)))
            {
                throw change.Refuse("The customer has already paid more than the new total.");
            }
        });

        AddSteps(r);
    }

    /// <summary>The lines below an order. The same rules hold when they are changed in the form of the order.</summary>
    private static void AddLines(ResourceBuilder<OrderLine> lines)
    {
        lines.Label("Item").Table(t => t
            .Column(l => l.Product.Name).Label("Product")
            .Column(l => l.Quantity).Total()
            .Column(l => l.UnitPrice).Money("EUR")
            .Computed("Amount", row => row.Get<int>("Quantity") * row.Get<decimal>("UnitPrice"), l => l.Quantity, l => l.UnitPrice).Money("EUR"));

        foreach (var ability in new[] { Ability.Create, Ability.Update, Ability.Delete })
        {
            lines.AllowWhen(ability, _ => l => l.Order.Status == OrderStatus.New);
        }

        lines.AfterSave(async change =>
        {
            if (!await Totals.UpdateAsync(change.Context.Get<OrderDeskDb>(), change.Get(l => l.OrderId)))
            {
                throw change.Refuse("The customer has already paid more than the new total.");
            }
        });
        lines.BeforeDelete(async change =>
        {
            var id = int.Parse(change.Key!, CultureInfo.InvariantCulture);
            if (!await Totals.UpdateAsync(change.Context.Get<OrderDeskDb>(), change.Get(l => l.OrderId), withoutLine: id))
            {
                throw change.Refuse("The customer has already paid more than the new total.");
            }
        });
    }

    /// <summary>One button for each step. A button only shows on orders that are ready for it.</summary>
    private static void AddSteps(ResourceBuilder<Order> r)
    {
        r.Action<PaymentInput>("Record payment", a => a
            .Icon("credit-card")
            .When(_ => o => o.Status == OrderStatus.New)
            .Form(f => f
                .Field(p => p.Method).Buttons().FullWidth()
                .Field(p => p.Amount).Money("EUR").Help("Leave it empty when everything that is open was paid.")
                .Field(p => p.Reference))
            .Run(async (run, input) =>
            {
                var db = run.Get<OrderDeskDb>();
                foreach (var order in run.Records)
                {
                    var open = order.Get(o => o.Total) - order.Get(o => o.PaidAmount);
                    var amount = input.Amount ?? open;
                    if (amount > open)
                    {
                        return ActionResult.Warning($"Only {open:0.00} is open on {order.Get(o => o.Number)}. Nothing was saved.");
                    }
                }

                foreach (var order in run.Records)
                {
                    var paid = order.Get(o => o.PaidAmount);
                    var amount = input.Amount ?? order.Get(o => o.Total) - paid;
                    if (amount > 0)
                    {
                        db.Add(new Payment
                        {
                            OrderId = int.Parse(order.Key, CultureInfo.InvariantCulture),
                            Amount = amount,
                            Method = input.Method,
                            Reference = input.Reference,
                            ReceivedAt = DateTimeOffset.UtcNow,
                        });
                        await db.SaveChangesAsync();
                    }

                    await order.UpdateAsync(o =>
                    {
                        o.Set(x => x.PaidAmount, paid + amount);
                        if (paid + amount >= o.Get(x => x.Total))
                        {
                            o.Set(x => x.Status, OrderStatus.Paid);
                        }
                    });
                }

                return ActionResult.Success("The payment is saved.");
            }));

        r.Action("Mark as packed", a => a
            .Icon("package-check")
            .When(_ => o => o.Status == OrderStatus.Paid)
            .Run(async run =>
            {
                foreach (var order in run.Records)
                {
                    await order.UpdateAsync(o => o.Set(x => x.Status, OrderStatus.Packed));
                }
            }));

        r.Action<ShipmentInput>("Ship", a => a
            .Icon("truck")
            .When(_ => o => o.Status == OrderStatus.Packed && o.ShippingMethod != ShippingMethod.PickUp)
            .Form(f => f
                .Field(s => s.Carrier).Suggestions("DHL", "UPS", "DPD")
                .Field(s => s.TrackingNumber))
            .Run(async (run, input) =>
            {
                foreach (var order in run.Records)
                {
                    await order.UpdateAsync(o =>
                    {
                        o.Set(x => x.Status, OrderStatus.Shipped);
                        o.Set(x => x.Carrier, input.Carrier);
                        o.Set(x => x.TrackingNumber, input.TrackingNumber);
                        o.Set(x => x.ShippedAt, DateTimeOffset.UtcNow);
                    });
                }
            }));

        r.Action("Mark as delivered", a => a
            .Icon("check")
            .When(_ => o => o.Status == OrderStatus.Shipped || (o.Status == OrderStatus.Packed && o.ShippingMethod == ShippingMethod.PickUp))
            .Run(async run =>
            {
                foreach (var order in run.Records)
                {
                    await order.UpdateAsync(o =>
                    {
                        o.Set(x => x.Status, OrderStatus.Delivered);
                        o.Set(x => x.DeliveredAt, DateTimeOffset.UtcNow);
                    });
                }
            }));

        r.Action("Packing slip", a => a
            .Icon("printer")
            .On(ActionPlace.Row | ActionPlace.Page)
            .When(_ => o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Packed)
            .Run(async run =>
            {
                var id = int.Parse(run.Records[0].Key, CultureInfo.InvariantCulture);
                var order = await run.Get<OrderDeskDb>().Orders.AsNoTracking()
                    .Include(o => o.Customer).Include(o => o.Lines).ThenInclude(l => l.Product)
                    .SingleAsync(o => o.Id == id);
                var text = new StringBuilder()
                    .AppendLine($"Packing slip {order.Number}").AppendLine()
                    .AppendLine(order.Customer.Name).AppendLine(order.Customer.Address).AppendLine(order.Customer.City).AppendLine();
                foreach (var line in order.Lines)
                {
                    text.AppendLine($"[ ] {line.Quantity} x {line.Product.Name} ({line.Product.Sku})");
                }

                return ActionResult.Download($"{order.Number}.txt", "text/plain", Encoding.UTF8.GetBytes(text.ToString()));
            }));

        r.Action<CancelInput>("Cancel order", a => a
            .Icon("ban").Tone(Tone.Danger)
            .When(_ => o => o.Status == OrderStatus.New || o.Status == OrderStatus.Paid || o.Status == OrderStatus.Packed)
            .Run(async (run, input) =>
            {
                var db = run.Get<OrderDeskDb>();
                foreach (var order in run.Records)
                {
                    var paid = order.Get(o => o.PaidAmount);
                    if (paid > 0)
                    {
                        db.Add(new Payment
                        {
                            OrderId = int.Parse(order.Key, CultureInfo.InvariantCulture),
                            Amount = -paid,
                            Method = PaymentMethod.BankTransfer,
                            Reference = "Refund",
                            ReceivedAt = DateTimeOffset.UtcNow,
                        });
                        await db.SaveChangesAsync();
                    }

                    await order.UpdateAsync(o =>
                    {
                        o.Set(x => x.Status, OrderStatus.Cancelled);
                        o.Set(x => x.PaidAmount, 0);
                        o.Set(x => x.Notes, $"Cancelled: {input.Reason}");
                    });
                }
            }));
    }
}
