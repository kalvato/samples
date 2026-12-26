using Kalvato.Files;
using Microsoft.EntityFrameworkCore;

namespace StockRoom.Data;

/// <summary>Remembers the moment that the sample movements lead up to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Movements with a higher number are yours, and stay where they are.</summary>
    public int LastMovement { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the sample movements along with the calendar, so that the last weeks are never empty.
/// Leave this file and the folder Pictures out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(StockDb db, IFileStore files)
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

        await AddPicturesAsync(files);
    }

    /// <summary>Moves the sample movements by the whole days that passed. Records that you add stay where they are.</summary>
    private static async Task MoveAsync(StockDb db, SampleClock clock)
    {
        var last = clock.Now;
        var days = Math.Floor((DateTimeOffset.UtcNow - last).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var movement in await db.Movements.Where(m => m.Id <= clock.LastMovement).ToListAsync())
        {
            movement.At = movement.At.AddDays(days);
        }

        clock.Now = last.AddDays(days);
        await db.SaveChangesAsync();
    }

    /// <summary>Puts the pictures of the sample products where the panel keeps its uploads.</summary>
    private static async Task AddPicturesAsync(IFileStore files)
    {
        var assembly = typeof(SampleData).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".jpg", StringComparison.Ordinal)))
        {
            await using var existing = await files.OpenAsync("products/" + name, default);
            if (existing is null)
            {
                await using var picture = assembly.GetManifestResourceStream(name)!;
                await files.SaveAsync("products/" + name, picture, "image/jpeg", default);
            }
        }
    }

    private static async Task FillAsync(StockDb db, DateTimeOffset now)
    {
        // The same numbers come out every time.
        var random = new Random(4);

        var categories = new[] { "Kitchen", "Living room", "Garden", "Desk" }.Select(name => new Category { Name = name }).ToList();
        Supplier[] suppliers =
        [
            new() { Name = "Northway Ceramics", Email = "orders@northway.example.com", Phone = "+44 20 7946 0311", DeliveryDays = 12 },
            new() { Name = "Alder & Pine", Email = "sales@alderpine.example.com", Phone = "+44 20 7946 0322", DeliveryDays = 7 },
            new() { Name = "Greenfield Tools", Email = "hello@greenfield.example.com", Phone = "+44 20 7946 0333", DeliveryDays = 5 },
        ];

        // Name, SKU, picture, category, supplier, price, cost, stock now, reorder at, shelf, sold on a normal day.
        (string Name, string Sku, string Photo, int Category, int Supplier, decimal Price, decimal Cost, int Stock, int ReorderAt, string Shelf, int Sold)[] goods =
        [
            ("Stoneware mug", "KIT-101", "mug", 0, 0, 14.50m, 5.20m, 86, 30, "A1", 5),
            ("Teapot, 1 l", "KIT-102", "teapot", 0, 0, 42.00m, 17.80m, 9, 10, "A1", 1),
            ("Mixing bowl", "KIT-103", "bowl", 0, 0, 24.00m, 9.40m, 31, 12, "A2", 2),
            ("Chopping board", "KIT-104", "board", 0, 1, 29.00m, 12.10m, 0, 8, "A3", 2),
            ("Glass bottle, 750 ml", "KIT-105", "bottle", 0, 0, 12.00m, 4.30m, 54, 20, "A2", 3),
            ("Table lamp", "LIV-201", "lamp", 1, 1, 79.00m, 34.50m, 14, 5, "B1", 1),
            ("Vase, blue", "LIV-202", "vase", 1, 0, 36.00m, 14.20m, 4, 6, "B2", 1),
            ("Scented candle", "LIV-203", "candle", 1, 0, 18.50m, 6.10m, 73, 25, "B2", 4),
            ("Woven cushion", "LIV-204", "cushion", 1, 1, 32.00m, 13.60m, 22, 10, "B3", 2),
            ("Wall clock", "LIV-205", "clock", 1, 1, 54.00m, 22.90m, 11, 4, "B1", 1),
            ("Terracotta pot", "GAR-301", "pot", 2, 0, 16.00m, 5.90m, 47, 15, "C1", 3),
            ("Watering can", "GAR-302", "can", 2, 2, 27.50m, 11.30m, 6, 8, "C2", 1),
            ("Hand trowel", "GAR-303", "trowel", 2, 2, 13.00m, 4.80m, 38, 12, "C2", 2),
            ("Bird house", "GAR-304", "birdhouse", 2, 1, 34.00m, 14.70m, 0, 4, "C3", 1),
            ("Notebook, lined", "DSK-401", "notebook", 3, 1, 9.50m, 3.10m, 128, 40, "D1", 7),
            ("Pencil cup", "DSK-402", "pencils", 3, 0, 15.00m, 5.60m, 19, 10, "D1", 1),
        ];

        foreach (var item in goods)
        {
            var product = new Product
            {
                Name = item.Name,
                Sku = item.Sku,
                Photo = $"products/{item.Photo}.jpg",
                Category = categories[item.Category],
                Supplier = suppliers[item.Supplier],
                Price = item.Price,
                Cost = item.Cost,
                Stock = item.Stock,
                ReorderAt = item.ReorderAt,
                Shelf = item.Shelf,
                IsForSale = item.Sku != "DSK-402",
            };

            // Goes back from today, day by day, so that every amount fits the one before.
            var stock = item.Stock;
            var full = item.ReorderAt * 4;
            for (var day = 0; day < 60; day++)
            {
                var evening = now.AddDays(-day).AddMinutes(-20 - random.Next(300));
                var sold = random.Next((item.Sold * 2) + 1);
                if (sold > 0)
                {
                    Add(evening, MovementKind.Sale, -sold, null);
                }

                if (stock > full)
                {
                    // Only a few were left before this delivery came.
                    Add(evening.AddHours(-3), MovementKind.Delivery, stock - random.Next(item.ReorderAt), $"Delivery note {4100 + random.Next(800)}");
                }
                else if (random.Next(45) == 0)
                {
                    Add(evening.AddHours(-2), MovementKind.Damaged, -1, "Broken in the shop");
                }
            }

            db.Add(product);

            void Add(DateTimeOffset at, MovementKind kind, int change, string? note)
            {
                product.Movements.Add(new Movement { At = at, Kind = kind, Change = change, Stock = stock, Note = note, By = kind == MovementKind.Sale ? "Web shop" : "Sam Porter" });
                stock -= change;
            }
        }

        await db.SaveChangesAsync();

        db.Add(new SampleClock
        {
            Now = now,
            LastMovement = await db.Movements.MaxAsync(x => x.Id),
        });
        await db.SaveChangesAsync();
    }
}
