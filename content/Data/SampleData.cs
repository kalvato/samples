using System.Text.Json;
using Kalvato.Files;
using Magazine.Admin;
using Magazine.Site;
using Microsoft.EntityFrameworkCore;

namespace Magazine.Data;

/// <summary>Remembers the moment that the sample dates belong to.</summary>
public class SampleClock
{
    public int Id { get; set; }

    public DateTimeOffset Now { get; set; }

    /// <summary>Articles with a higher number are yours, and stay where they are.</summary>
    public int LastArticle { get; set; }
}

/// <summary>
/// Fills an empty database, and moves the dates of the sample articles along with the calendar, so that something is always planned.
/// Leave this file and the folder Pictures out of your own app.
/// </summary>
public static class SampleData
{
    public static async Task PrepareAsync(MagazineDb db, IFileStore files)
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

    /// <summary>Moves the sample articles by the whole days that passed. Records that you add stay where they are.</summary>
    private static async Task MoveAsync(MagazineDb db, SampleClock clock)
    {
        var days = Math.Floor((DateTimeOffset.UtcNow - clock.Now).TotalDays);
        if (days < 1)
        {
            return;
        }

        foreach (var article in await db.Articles.Where(a => a.Id <= clock.LastArticle).ToListAsync())
        {
            article.UpdatedAt = article.UpdatedAt.AddDays(days);
            article.PublishAt = article.PublishAt?.AddDays(days);
        }

        clock.Now = clock.Now.AddDays(days);
        await db.SaveChangesAsync();
    }

    /// <summary>Puts the pictures of the sample articles where the panel keeps its uploads.</summary>
    private static async Task AddPicturesAsync(IFileStore files)
    {
        var assembly = typeof(SampleData).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".jpg", StringComparison.Ordinal)))
        {
            await using var existing = await files.OpenAsync($"{SitePages.Pictures}/{name}", default);
            if (existing is null)
            {
                await using var picture = assembly.GetManifestResourceStream(name)!;
                await files.SaveAsync($"{SitePages.Pictures}/{name}", picture, "image/jpeg", default);
            }
        }
    }

    private static async Task FillAsync(MagazineDb db, DateTimeOffset now)
    {
        Author[] authors =
        [
            new() { Name = "Clara Nunes", About = "keeps a kitchen garden behind an old mill, and writes down what goes wrong." },
            new() { Name = "Oliver Bennett", About = "grows vegetables on a balcony of six square meters." },
            new() { Name = "Ingrid Solberg", About = "cooks for a big family, mostly from her own beds." },
        ];
        var tags = new[] { "Vegetables", "Herbs", "Soil", "Recipes", "Balcony", "Wildlife", "Winter" }.ToDictionary(name => name, name => new Tag { Name = name });

        // Title, cover, author, tags, status, goes online in how many days, summary, text.
        (string Title, string? Cover, int Author, string Tags, ArticleStatus Status, double? Day, string Summary, string Body)[] articles =
        [
            ("Tomatoes that ripen on a balcony", "tomatoes", 1, "Vegetables,Balcony", ArticleStatus.Published, -1.2, "Small sorts, a big pot and a warm wall are all you need for a bowl of tomatoes every week.",
                "<p>A balcony gets hot, and tomatoes like that. What they do not like is a small pot that dries out by noon.</p><h2>Choose a small sort</h2><p>Cherry tomatoes ripen weeks before the big ones, and a plant keeps going until the first cold nights.</p><ul><li>One plant for each pot of at least 20 liters</li><li>A stick of one and a half meters, from the first day</li><li>Water in the morning, at the soil and not on the leaves</li></ul><h2>Take out the side shoots</h2><p>Break off the shoots that grow between the stem and a leaf. The plant then puts its strength into the fruit.</p>"),
            ("Three herbs for a north window", "herbs", 0, "Herbs,Balcony", ArticleStatus.Published, -4.4, "Mint, parsley and chives forgive a dark kitchen. Basil does not.",
                "<p>Most herbs come from sunny hills, and sulk behind a north window. These three do well there.</p><ol><li><strong>Mint</strong> grows anywhere, so give it a pot of its own.</li><li><strong>Parsley</strong> is slow at first, and then lasts a year.</li><li><strong>Chives</strong> come back a week after you cut them.</li></ol><p>Turn the pots a little every few days, or everything leans toward the glass.</p>"),
            ("Why your carrots grow legs", "carrots", 0, "Vegetables,Soil", ArticleStatus.Published, -8.1, "A carrot splits when it meets a stone. The cure is a loose bed, not a better seed.",
                "<p>A carrot grows straight down until something is in the way. Then it goes around on both sides.</p><h2>Prepare the bed</h2><p>Loosen the soil as deep as your hand is long, twice. Take out stones, and do not add fresh compost: that makes legs too.</p><blockquote><p>Sow thinly, and you save yourself the thinning.</p></blockquote><p>Cover the row with a board until the first green shows. It keeps the seeds damp.</p>"),
            ("A corner for wild bees", "bees", 2, "Wildlife", ArticleStatus.Published, -13.3, "Leave a square meter alone, and half of the work in your garden gets done for you.",
                "<p>Most wild bees live alone, and three out of four nest in the ground. They need a bare, sunny patch more than they need a bee hotel.</p><h2>What to plant</h2><ul><li>Crocus and willow for the first warm days</li><li>Thyme, sage and borage for the summer</li><li>Ivy for the autumn, when little else flowers</li></ul>"),
            ("Compost without the smell", "compost", 1, "Soil", ArticleStatus.Published, -19.6, "A heap that smells is too wet. Torn cardboard fixes it in a day.",
                "<p>Good compost smells like a forest. If yours does not, it needs air.</p><p>For every bucket of kitchen scraps, add a bucket of something dry: leaves, straw or torn cardboard. Turn the heap when you think of it.</p><h2>What stays out</h2><p>Meat, cooked food and glossy paper.</p>"),
            ("Pumpkin soup for a full table", "soup", 2, "Recipes,Vegetables", ArticleStatus.Published, -26.2, "One pumpkin, two onions and an hour. It tastes better the next day.",
                "<p>For eight people.</p><ul><li>1.5 kg pumpkin, in pieces</li><li>2 onions and 3 cloves of garlic</li><li>1.2 liters of stock</li><li>A thumb of ginger</li></ul><ol><li>Roast the pumpkin for 35 minutes at 200 °C.</li><li>Soften the onions, garlic and ginger in butter.</li><li>Add the pumpkin and the stock, and cook for ten minutes.</li><li>Blend, and add salt and a little lemon.</li></ol>"),
            ("When is a pumpkin ready?", "pumpkin", 2, "Vegetables", ArticleStatus.Published, -33.7, "Knock on it, look at the stem, and try your thumbnail.",
                "<p>A ripe pumpkin sounds hollow, its stem looks like cork, and your thumbnail leaves no mark in the skin.</p><p>Cut it with a hand of stem, and let it lie in the sun for a week. It then keeps until spring.</p>"),
            ("The garden in the cold months", "winter", 0, "Winter,Soil", ArticleStatus.Published, -41.5, "There is little to do outside, and that is the point.",
                "<p>Cover the beds with leaves, clean the tools, and leave the dry stems standing. Insects sleep in them.</p><h2>Still growing</h2><p>Kale, leeks and lamb's lettuce do not mind the frost. Pick them on a mild day.</p>"),
            ("Water less, but deeper", null, 1, "Soil,Vegetables", ArticleStatus.Published, -52.8, "A little water every day makes lazy roots. Twice a week makes strong ones.",
                "<p>Roots go where the water is. If only the surface is wet, they stay there, and the first hot day is too much.</p><p>Give each plant a full can twice a week, early in the morning.</p>"),
            ("Pickled carrots in ten minutes", "carrots", 2, "Recipes,Vegetables", ArticleStatus.Published, 1.3, "Vinegar, sugar, salt and patience until tomorrow.",
                "<p>Cut 500 g of carrots into sticks. Boil 250 ml of vinegar, 250 ml of water, two spoons of sugar and one of salt. Pour it over, close the jar, and wait a day.</p>"),
            ("Herbs for the freezer", "herbs", 0, "Herbs,Recipes", ArticleStatus.Published, 4.2, "Chop, cover with oil, freeze. Summer comes out in cubes.",
                "<p>Fill an ice cube tray with chopped herbs, cover them with olive oil, and freeze. One cube is right for a pan of vegetables.</p>"),
            ("A plan for next year's beds", "tomatoes", 1, "Vegetables,Winter", ArticleStatus.Published, 9.4, "Four beds, four families, and nobody stays in the same place.",
                "<p>Move each family of plants one bed on every year: beans, cabbages, roots, tomatoes. Diseases then find an empty table.</p>"),
            ("Feeding birds the right way", "winter", 2, "Wildlife,Winter", ArticleStatus.Review, null, "Start late, stay regular, and keep the table clean.",
                "<p>Birds need help when the ground is frozen. Sunflower seeds suit nearly all of them. Bread suits none.</p>"),
            ("Leaf mold, the slow gold", "compost", 0, "Soil,Winter", ArticleStatus.Review, null, "Leaves, a bag and two years of doing nothing.",
                "<p>Fill a bag with wet leaves, make a few holes, and forget it behind the shed. After two years you have the best potting soil there is.</p>"),
            ("Growing garlic from one clove", null, 1, "Vegetables", ArticleStatus.Draft, null, "Put it in the ground before the frost, and wait for summer.",
                "<p>Pointed end up, as deep as your thumb, a hand apart.</p>"),
            ("Our favorite seed catalogs", null, 2, "Vegetables", ArticleStatus.Draft, null, "Still collecting. Send me yours.", ""),
        ];
        foreach (var (title, cover, author, names, status, day, summary, body) in articles)
        {
            var publishAt = day is { } days ? now.AddDays(days) : (DateTimeOffset?)null;
            db.Add(new Article
            {
                Title = title,
                Slug = Slugs.Of(title),
                Summary = summary,
                Cover = cover is null ? null : $"{SitePages.Pictures}/{cover}.jpg",
                Body = body,
                Author = authors[author],
                Status = status,
                PublishAt = publishAt,
                UpdatedAt = publishAt < now ? publishAt.Value.AddHours(-3) : now.AddHours(-2 - (title.Length % 40)),
                Tags = [.. names.Split(',').Select(name => tags[name])],
            });
        }

        db.Add(new SitePage
        {
            Title = "About us",
            Slug = "about-us",
            Position = 0,
            Blocks = Store(
                ("text", new TextBlock { Body = "<p>The Kitchen Garden is written by three people who grow food in very different places: a garden, a balcony and a field behind a school.</p><p>We only write about what we have tried ourselves.</p>" }),
                ("picture", new PictureBlock { File = $"{SitePages.Pictures}/herbs.jpg", Caption = "The window where it started." }),
                ("quote", new QuoteBlock { Text = "A garden is never finished, and neither is a good notebook.", Name = "Clara Nunes" }),
                ("latest-articles", new LatestBlock())),
        });
        db.Add(new SitePage
        {
            Title = "Write for us",
            Slug = "write-for-us",
            Position = 1,
            Blocks = Store(
                ("text", new TextBlock { Title = "What we look for", Body = "<p>One thing that you tried, what went wrong, and what you do differently now. Around 500 words are enough.</p>" }),
                ("text", new TextBlock { Title = "How it works", Body = "<ol><li>Send us two sentences about your idea.</li><li>We answer within a week.</li><li>You write, and we add the pictures.</li></ol>" })),
        });
        await db.SaveChangesAsync();

        db.Add(new SampleClock { Now = now, LastArticle = await db.Articles.MaxAsync(a => a.Id) });
        await db.SaveChangesAsync();
    }

    private static string Store(params (string Type, object Values)[] blocks) => JsonSerializer.Serialize(blocks.Select(block => new { type = block.Type, values = block.Values }));
}
