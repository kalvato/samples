using System.Linq.Expressions;
using Kalvato;
using Kalvato.Files;
using Magazine.Data;
using Microsoft.EntityFrameworkCore;

namespace Magazine.Site;

/// <summary>The addresses of the site. It only reads what the panel has saved.</summary>
public static class SitePages
{
    /// <summary>The folder in the file store for the pictures of the site. Readers can open these, and nothing else.</summary>
    public const string Pictures = "site";

    /// <summary>What readers can see. Everything else stays between the editors.</summary>
    private static Expression<Func<Article, bool>> Online
    {
        get
        {
            var now = DateTimeOffset.UtcNow;
            return a => a.Status == ArticleStatus.Published && a.PublishAt <= now;
        }
    }

    public static void Map(WebApplication app)
    {
        app.MapGet("/", async (Html html, MagazineDb db) => await html.PageAsync(null, html.Cards(await LatestAsync(db, 24), first: true)));

        app.MapGet("/articles/{slug}", async (string slug, HttpContext http, Html html, MagazineDb db) =>
        {
            var article = await db.Articles.AsNoTracking().Include(a => a.Author).Include(a => a.Tags).Where(Online).SingleOrDefaultAsync(a => a.Slug == slug);
            if (article is null && http.User.Identity?.IsAuthenticated == true)
            {
                // Editors can look at an article before it is online. Check their role here when other people can sign in too.
                article = await db.Articles.AsNoTracking().Include(a => a.Author).Include(a => a.Tags).SingleOrDefaultAsync(a => a.Slug == slug);
                return article is null ? await html.NotFoundAsync() : await html.PageAsync(article.Title, html.Article(article, isPreview: true));
            }

            return article is null ? await html.NotFoundAsync() : await html.PageAsync(article.Title, html.Article(article, isPreview: false));
        });

        app.MapGet("/tags/{name}", async (string name, Html html, MagazineDb db) =>
        {
            var articles = await db.Articles.AsNoTracking().Include(a => a.Author).Where(Online).Where(a => a.Tags.Any(t => t.Name == name)).OrderByDescending(a => a.PublishAt).ToListAsync();
            return articles.Count == 0 ? await html.NotFoundAsync() : await html.PageAsync(name, $"<h1>{Html.Encode(name)}</h1>{html.Cards(articles)}");
        });

        app.MapGet("/pictures/{name}", async (string name, IFileStore files, CancellationToken stop) =>
        {
            var type = Path.GetExtension(name).ToLowerInvariant() switch { ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp", ".gif" => "image/gif", ".avif" => "image/avif", _ => null };
            return type is not null && Path.GetFileName(name) == name && await files.OpenAsync($"{Pictures}/{name}", stop) is { } picture
                ? Results.Stream(picture, type)
                : Results.NotFound();
        });

        app.MapGet("/{slug}", async (string slug, Html html, MagazineDb db) =>
        {
            var page = await db.SitePages.AsNoTracking().SingleOrDefaultAsync(p => p.Slug == slug);
            return page is null ? await html.NotFoundAsync() : await html.PageAsync(page.Title, $"<h1>{Html.Encode(page.Title)}</h1>{html.Blocks(page.Blocks, await LatestAsync(db, 12))}");
        });
    }

    private static Task<List<Article>> LatestAsync(MagazineDb db, int count) =>
        db.Articles.AsNoTracking().Include(a => a.Author).Where(Online).OrderByDescending(a => a.PublishAt).Take(count).ToListAsync();
}
