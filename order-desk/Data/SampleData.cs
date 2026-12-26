using Microsoft.EntityFrameworkCore;

namespace OrderDesk.Data;

/// <summary>Remembers the moment that the sample orders lead up to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Orders with a higher number are yours, and stay where they are.</summary>
    public int LastOrder { get; set; }

    /// <summary>Payments with a higher number are yours, and stay where they are.</summary>
    public int LastPayment { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample orders along with the calendar, so that the last weeks are never empty.
/// Leave this file out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(OrderDeskDb db)
    {
        // Good enough to try things out. A real app uses migrations.
        await db.Database.EnsureCreatedAsync();
        var clock = await db.SampleClocks.SingleOrDefaultAsync();
        if (clock is null)
        {
            await FillAsync(db, DateTimeOffset.UtcNow);
        }
        else
        {
            await MoveAsync(db, clock);
        }
    }

    /// <summary>Moves the sample orders by the whole days that passed. Orders that you add stay where they are.</summary>
    private static async Task MoveAsync(OrderDeskDb db, SampleClock clock)
    {
        var last = clock.Now;
        var days = Math.Floor((DateTimeOffset.UtcNow - last).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var order in await db.Orders.Include(o => o.Payments).Where(o => o.Id <= clock.LastOrder).ToListAsync())
        {
            order.PlacedAt = Move(order.PlacedAt)!.Value;
            order.ShippedAt = Move(order.ShippedAt);
            order.DeliveredAt = Move(order.DeliveredAt);
            foreach (var payment in order.Payments.Where(p => p.Id <= clock.LastPayment))
            {
                payment.ReceivedAt = Move(payment.ReceivedAt)!.Value;
            }
        }

        clock.Now = last.AddDays(days);
        await db.SaveChangesAsync();

        DateTimeOffset? Move(DateTimeOffset? date) => date <= last ? date.Value.AddDays(days) : date;
    }

    private static async Task FillAsync(OrderDeskDb db, DateTimeOffset now)
    {
        // The same numbers come out every time.
        var random = new Random(11);

        (string Name, string Sku, decimal Price)[] goods =
        [
            ("House blend, 1 kg", "COF-101", 24.00m), ("Ethiopia Guji, 250 g", "COF-102", 13.50m), ("Colombia Huila, 250 g", "COF-103", 12.00m),
            ("Decaf, 250 g", "COF-104", 12.50m), ("Espresso roast, 1 kg", "COF-105", 26.00m), ("Paper filters, 100 pieces", "ACC-201", 6.50m),
            ("Pour-over dripper", "ACC-202", 28.00m), ("Glass server", "ACC-203", 32.00m), ("Hand grinder", "ACC-204", 89.00m),
            ("Gooseneck kettle", "ACC-205", 74.00m), ("Kitchen scale", "ACC-206", 45.00m), ("Stoneware mug", "CUP-301", 18.00m),
            ("Espresso cups, set of 4", "CUP-302", 36.00m), ("Travel cup", "CUP-303", 27.50m), ("Milk jug", "ACC-207", 21.00m), ("Tamper", "ACC-208", 34.00m),
        ];
        var products = goods.Select(item => new Product { Name = item.Name, Sku = item.Sku, Price = item.Price }).ToList();
        products[14].IsForSale = false;

        (string Name, string Street, string City)[] people =
        [
            ("Hannah Weber", "Lindenstrasse 14", "Berlin"), ("Oliver Bennett", "22 Orchard Road", "Bristol"), ("Camille Laurent", "8 rue des Tanneurs", "Lyon"),
            ("Marco Ferri", "Via Garibaldi 31", "Turin"), ("Ingrid Solberg", "Storgata 5", "Bergen"), ("Tom Janssen", "Prinsengracht 210", "Amsterdam"),
            ("Lucia Romero", "Calle Mayor 47", "Valencia"), ("Peter Novak", "Dlouha 12", "Prague"), ("Aoife Kelly", "3 Harbour Street", "Galway"),
            ("Jonas Lindqvist", "Kungsgatan 40", "Gothenburg"), ("Maria Costa", "Rua das Flores 66", "Porto"), ("Emil Hansen", "Vestergade 19", "Aarhus"),
            ("Greta Vogel", "Marktplatz 2", "Vienna"), ("Daniel Hughes", "17 Castle Lane", "Cardiff"), ("Sophie Martin", "25 avenue Foch", "Nantes"),
            ("Corner Cafe", "91 Mill Road", "Cambridge"), ("Studio Nord", "Elbchaussee 120", "Hamburg"), ("Hotel Bellevue", "Quai du Mont-Blanc 7", "Geneva"),
        ];
        var customers = people.Select((person, index) => new Customer
        {
            Name = person.Name,
            Email = $"{person.Name.ToLowerInvariant().Replace(' ', '.')}@example.com",
            Phone = $"+44 20 7946 0{100 + index}",
            Address = person.Street,
            City = person.City,
        }).ToList();

        string[] carriers = ["DHL", "UPS", "DPD"];
        const int count = 260;
        for (var index = 0; index < count; index++)
        {
            // The newest order is an hour old, and there are about three a day.
            var age = TimeSpan.FromHours(1 + ((count - 1 - index) * 8.2) + (random.NextDouble() * 5));
            var placed = now - age;
            var status = index % 17 == 5 ? OrderStatus.Cancelled : age.TotalDays switch
            {
                < 1.2 => OrderStatus.New,
                < 2.2 => OrderStatus.Paid,
                < 3.2 => OrderStatus.Packed,
                < 6 => OrderStatus.Shipped,
                _ => OrderStatus.Delivered,
            };
            var method = random.Next(10) switch { < 6 => ShippingMethod.Standard, < 9 => ShippingMethod.Express, _ => ShippingMethod.PickUp };
            var lines = products.OrderBy(_ => random.Next()).Take(1 + random.Next(4))
                .Select(product => new OrderLine { Product = product, Quantity = 1 + random.Next(3), UnitPrice = product.Price }).ToList();
            var order = new Order
            {
                Number = $"SO-{1001 + index}",
                Customer = customers[random.Next(customers.Count)],
                Status = status,
                PlacedAt = placed,
                Notes = index % 9 == 0 ? "Please ring the bell twice." : null,
                ShippingMethod = method,
                ShippingCost = ShippingCosts.Of(method),
                Subtotal = lines.Sum(line => line.Quantity * line.UnitPrice),
                Lines = lines,
            };
            order.Total = order.Subtotal + order.ShippingCost;

            if (status is not (OrderStatus.New or OrderStatus.Cancelled))
            {
                order.PaidAmount = order.Total;
                order.Payments.Add(new Payment { Amount = order.Total, Method = (PaymentMethod)(index % 5 / 2), ReceivedAt = placed.AddMinutes(40), Reference = $"P-{70200 + index}" });
            }
            else if (status == OrderStatus.New && order.Total > 80)
            {
                // Some customers pay in parts.
                order.PaidAmount = 50;
                order.Payments.Add(new Payment { Amount = 50, Method = PaymentMethod.BankTransfer, ReceivedAt = placed.AddMinutes(30), Reference = "Deposit" });
            }

            if (status is OrderStatus.Shipped or OrderStatus.Delivered)
            {
                order.ShippedAt = placed.AddDays(3);
                if (method != ShippingMethod.PickUp)
                {
                    order.Carrier = carriers[index % carriers.Length];
                    order.TrackingNumber = $"{order.Carrier}{4_400_000 + (index * 731)}";
                }
            }

            if (status == OrderStatus.Delivered)
            {
                order.DeliveredAt = placed.AddDays(5);
            }

            db.Add(order);
        }

        db.AddRange(products);
        db.AddRange(customers);
        await db.SaveChangesAsync();

        db.Add(new SampleClock
        {
            Now = now,
            LastOrder = await db.Orders.MaxAsync(x => x.Id),
            LastPayment = await db.Set<Payment>().MaxAsync(x => x.Id),
        });
        await db.SaveChangesAsync();
    }
}
