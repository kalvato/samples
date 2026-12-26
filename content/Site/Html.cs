using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Kalvato;
using Kalvato.Files;
using Magazine.Data;
using Microsoft.EntityFrameworkCore;

namespace Magazine.Site;

/// <summary>
/// Writes the pages of the site. It is kept small, so that the sample needs no view engine.
/// In your own app, Razor Pages or Blazor read the same tables.
/// </summary>
public sealed class Html(MagazineDb db, IKalvatoSettings settings, IHtmlCleaner cleaner)
{
    public static string Encode(string? text) => WebUtility.HtmlEncode(text ?? "");

    public async Task<IResult> PageAsync(string? title, string content, int status = 200)
    {
        var site = await settings.GetAsync<SiteSettings>();
        var menu = await db.SitePages.AsNoTracking().Where(p => p.InMenu).OrderBy(p => p.Position).Select(p => new { p.Title, p.Slug }).ToListAsync();
        var html = $"""
            <!doctype html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{Encode(title is null ? site.Name : $"{title} | {site.Name}")}</title>
            <style>{Css}</style>
            </head>
            <body>
            <header><div><a class="name" href="/">{Encode(site.Name)}</a><p>{Encode(site.Tagline)}</p></div>
            <nav>{string.Concat(menu.Select(page => $"<a href=\"/{Encode(page.Slug)}\">{Encode(page.Title)}</a>"))}</nav></header>
            <main>{content}</main>
            <footer>{Encode(site.Footer)}</footer>
            </body>
            </html>
            """;
        return Results.Content(html, "text/html; charset=utf-8", statusCode: status);
    }

    public Task<IResult> NotFoundAsync() => PageAsync("Not found", "<h1>This page does not exist</h1><p><a href=\"/\">All articles</a></p>", 404);

    public string Cards(IEnumerable<Article> articles, bool first = false) =>
        $"<div class=\"cards{(first ? " first" : "")}\">" + string.Concat(articles.Select(article => $"""
            <article><a href="/articles/{Encode(article.Slug)}">{Picture(article.Cover)}<h2>{Encode(article.Title)}</h2></a>
            <p>{Encode(article.Summary)}</p><small>{Encode(article.Author.Name)}, {Date(article.PublishAt)}</small></article>
            """)) + "</div>";

    public string Article(Article article, bool isPreview) => $"""
        {(isPreview ? "<p class=\"notice\">Only editors see this. The article is not online yet.</p>" : "")}
        <article class="text"><h1>{Encode(article.Title)}</h1>
        <small>{Encode(article.Author.Name)}{(article.PublishAt is null ? "" : ", " + Date(article.PublishAt))}</small>
        {Picture(article.Cover)}
        <p class="summary">{Encode(article.Summary)}</p>
        {cleaner.Clean(article.Body ?? "")}
        <p class="tags">{string.Concat(article.Tags.OrderBy(tag => tag.Name).Select(tag => $"<a href=\"/tags/{Uri.EscapeDataString(tag.Name)}\">{Encode(tag.Name)}</a>"))}</p>
        <p class="author"><b>{Encode(article.Author.Name)}</b> {Encode(article.Author.About)}</p></article>
        """;

    /// <summary>Shows the blocks of a page. The panel stores them as a list of { "type", "values" }.</summary>
    public string Blocks(string? json, IReadOnlyList<Article> latest)
    {
        var html = new StringBuilder();
        using var blocks = JsonDocument.Parse(string.IsNullOrEmpty(json) ? "[]" : json);
        foreach (var block in blocks.RootElement.EnumerateArray())
        {
            string? Value(string name) => block.GetProperty("values").TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null ? value.ToString() : null;
            var title = Value("Title") is { Length: > 0 } text ? $"<h2>{Encode(text)}</h2>" : "";
            html.Append(block.GetProperty("type").GetString() switch
            {
                "text" => $"<section class=\"text\">{title}{cleaner.Clean(Value("Body") ?? "")}</section>",
                "picture" => $"<figure>{Picture(Value("File"))}<figcaption>{Encode(Value("Caption"))}</figcaption></figure>",
                "quote" => $"<blockquote><p>{Encode(Value("Text"))}</p><cite>{Encode(Value("Name"))}</cite></blockquote>",
                "latest-articles" => title + Cards(latest.Take(int.TryParse(Value("Count"), CultureInfo.InvariantCulture, out var count) ? count : 3)),
                _ => "",
            });
        }

        return html.ToString();
    }

    private static string Picture(string? file) =>
        file is null ? "<span class=\"empty\"></span>" : $"<img src=\"/pictures/{Encode(Path.GetFileName(file))}\" alt=\"\">";

    private static string Date(DateTimeOffset? date) => date?.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture) ?? "";

    private const string Css = """
        :root{color-scheme:light dark;--text:#24302a;--soft:#5d6b63;--line:#dfe5dc;--back:#fbfbf7;--accent:#2f6d49;--panel:#eef2ea}
        @media(prefers-color-scheme:dark){:root{--text:#e8ede9;--soft:#a3b0a8;--line:#2f3a34;--back:#141a17;--accent:#8fcea8;--panel:#1e2723}}
        *{box-sizing:border-box}body{margin:0;background:var(--back);color:var(--text);font:17px/1.65 system-ui,sans-serif}
        header,main,footer{max-width:1080px;margin:auto;padding:0 24px}
        header{display:flex;flex-wrap:wrap;gap:12px 40px;align-items:end;justify-content:space-between;padding-block:36px 28px}
        header p{margin:2px 0 0;color:var(--soft)}.name{font:600 30px/1.2 Georgia,serif;color:inherit;text-decoration:none}
        nav{display:flex;flex-wrap:wrap;gap:22px}a{color:var(--accent)}nav a{text-decoration:none;font-weight:600}
        h1,h2,h3{font-family:Georgia,serif;font-weight:600;line-height:1.2;text-wrap:balance}h1{font-size:clamp(30px,5vw,44px);margin:24px 0 12px}h2{font-size:23px;margin:14px 0 6px}
        img,.empty{display:block;width:100%;aspect-ratio:16/9;object-fit:cover;border-radius:10px;background:var(--panel)}
        small,figcaption,cite{color:var(--soft);font-size:15px;font-style:normal}
        .cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(100%,300px),1fr));gap:36px 28px;margin:20px 0 40px}
        .cards a{color:inherit;text-decoration:none}.cards a:hover h2{color:var(--accent)}.cards p{margin:0 0 6px;color:var(--soft)}
        @media(min-width:760px){.first article:first-child{grid-column:1/-1;display:grid;grid-template-columns:3fr 2fr;column-gap:32px}.first article:first-child a{display:contents}
        .first article:first-child :is(img,.empty){grid-row:1/5}.first article:first-child h2{font-size:34px;margin:0;align-self:end}.first article:first-child p{margin-top:10px}}
        .text,figure,blockquote{max-width:700px;margin:0 auto 32px}.text img{margin:20px 0}.summary{font-size:20px;color:var(--soft)}
        main>h1{max-width:700px;margin-inline:auto}blockquote{border-left:4px solid var(--accent);padding-left:22px;font:22px/1.5 Georgia,serif}blockquote p{margin:0 0 6px}
        .tags{display:flex;flex-wrap:wrap;gap:8px}.tags a{background:var(--panel);padding:3px 12px;border-radius:99px;text-decoration:none;font-size:15px}
        .author{border-top:1px solid var(--line);padding-top:18px;color:var(--soft)}.author b{color:var(--text)}
        .notice{background:#f6d98b;color:#3b2c05;padding:10px 16px;border-radius:8px}footer{border-top:1px solid var(--line);margin-top:40px;padding-block:24px 40px;color:var(--soft)}
        """;
}
