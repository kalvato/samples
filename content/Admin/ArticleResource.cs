using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Magazine.Data;
using Magazine.Site;
using Microsoft.EntityFrameworkCore;

namespace Magazine.Admin;

/// <summary>What the button "Publish" asks for.</summary>
public sealed class PublishInput
{
    public DateTimeOffset? PublishAt { get; set; }
}

public sealed class ArticleResource : Resource<Article>
{
    public override void Configure(ResourceBuilder<Article> r)
    {
        r.Menu(null, order: 1).Icon("newspaper");
        r.MenuBadge(a => a.Status == ArticleStatus.Review, Tone.Warning);
        r.Comments();

        r.Table(t => t
            .Column(a => a.Cover).Image()
            .Column(a => a.Title).Strong().Searchable().Sortable()
            .Column(a => a.Status).Badge().Sortable()
            .Loaded("Tags", LoadTagsAsync, a => a.Id).Tags()
            .Column(a => a.Author.Name).Label("Author").Sortable()
            .Column(a => a.PublishAt).Label("Goes online").Ago().Sortable()
            .Column(a => a.UpdatedAt).Label("Changed").Ago().Sortable()
            .Filter(a => a.Status)
            .Filter(a => a.Tags)
            .Filter(a => a.Author)
            .Filter(a => a.PublishAt, "Goes online")
            .Tab("All")
            .Tab("Online", _ => a => a.Status == ArticleStatus.Published && a.PublishAt <= DateTimeOffset.UtcNow, "globe", Tone.Success)
            .Tab("Planned", _ => a => a.Status == ArticleStatus.Published && a.PublishAt > DateTimeOffset.UtcNow, "calendar-clock", Tone.Info)
            .Tab("To review", _ => a => a.Status == ArticleStatus.Review, "eye", Tone.Warning)
            .Tab("Drafts", _ => a => a.Status == ArticleStatus.Draft, "pencil-line")
            .Cards()
            .Calendar(a => a.PublishAt)
            .DefaultSort(a => a.UpdatedAt, descending: true));

        r.Form(f => f.Split(
            main => main
                .Field(a => a.Title).FullWidth().Focus().OnChange(form =>
                {
                    // The address follows the title until the article is saved. After that it stays, because others may link to it.
                    if (form.IsNew)
                    {
                        form.Set(a => a.Slug, Slugs.Of(form.Get(a => a.Title)));
                    }
                })
                .Field(a => a.Summary).LongText().Help("One or two sentences for the list of articles.")
                .Field(a => a.Body).Label("Text").RichText(),
            side => side
                .Field(a => a.Cover).Image(maxMegabytes: 5, folder: SitePages.Pictures)
                .Field(a => a.Author)
                .Field(a => a.Tags).Select(canCreate: true).Items(max: 5)
                .Field(a => a.Slug).Label("Address").Unique().Prefix("/articles/")
                .Field(a => a.PublishAt).Label("Goes online").Help("Only counts for a published article. Until then, readers do not see it.")));

        r.View(v => v
            .Section("Article", s => s
                .Entry(a => a.Status, e => e.Badge())
                .Entry(a => a.PublishAt, e => e.Label("Goes online").DateTime())
                .Entry(a => a.Author.Name, e => e.Label("Author"))
                .Entry("Tags")
                .Entry(a => a.Slug, e => e.Label("Address").Copyable())
                .Entry(a => a.UpdatedAt, e => e.Label("Changed").DateTime()), columns: 3)
            .Section("Text", s => s
                .Entry(a => a.Cover, e => e.Image())
                .Entry(a => a.Summary, e => e.Wrap())
                .Entry(a => a.Body, e => e.Label("Text").RichText()), columns: 1));

        r.BeforeSave(change =>
        {
            change.Set(a => a.UpdatedAt, DateTimeOffset.UtcNow);
            return Task.CompletedTask;
        });

        AddSteps(r);
    }

    /// <summary>The tags of all rows of a page of the list, in one query.</summary>
    private static async Task<IReadOnlyList<object?>> LoadTagsAsync(KalvatoContext context, IReadOnlyList<RecordData> rows)
    {
        var ids = rows.Select(row => row.Get<int>("Id")).ToList();
        var found = await context.Get<MagazineDb>().Articles.Where(a => ids.Contains(a.Id))
            .Select(a => new { a.Id, Tags = a.Tags.OrderBy(t => t.Name).Select(t => t.Name).ToList() }).ToDictionaryAsync(a => a.Id, a => string.Join(',', a.Tags));
        return [.. ids.Select(id => (object?)found.GetValueOrDefault(id))];
    }

    private static void AddSteps(ResourceBuilder<Article> r)
    {
        r.Action("Send to review", a => a
            .Icon("eye")
            .When(_ => x => x.Status == ArticleStatus.Draft)
            .Run(run => SetStatusAsync(run, ArticleStatus.Review)));

        r.Action<PublishInput>("Publish", a => a
            .Icon("globe")
            .When(_ => x => x.Status != ArticleStatus.Published)
            .Form(f => f.Field(p => p.PublishAt).Label("Goes online").Help("Leave it empty to publish now.").FullWidth())
            .Run(async (run, input) =>
            {
                if (run.Records.FirstOrDefault(x => string.IsNullOrWhiteSpace(x.Get(a => a.Body))) is { } empty)
                {
                    return ActionResult.Warning($"\"{empty.Get(a => a.Title)}\" has no text yet. Nothing was published.");
                }

                foreach (var article in run.Records)
                {
                    await article.UpdateAsync(x =>
                    {
                        x.Set(a => a.Status, ArticleStatus.Published);
                        x.Set(a => a.PublishAt, input.PublishAt ?? DateTimeOffset.UtcNow);
                    });
                }

                return ActionResult.Success(input.PublishAt > DateTimeOffset.UtcNow ? "It goes online at that time." : "It is online.");
            }));

        r.Action("Take offline", a => a
            .Icon("undo-2")
            .When(_ => x => x.Status == ArticleStatus.Published)
            .Confirm("Readers can no longer open it. It becomes a draft again.")
            .Run(run => SetStatusAsync(run, ArticleStatus.Draft)));

        r.Action("Show on the site", a => a
            .Icon("external-link")
            .On(ActionPlace.Row | ActionPlace.Page)
            .Run(run => Task.FromResult<ActionResult?>(ActionResult.OpenPage($"/articles/{run.Records[0].Get(x => x.Slug)}"))));
    }

    private static async Task SetStatusAsync(ActionRun<Article> run, ArticleStatus status)
    {
        foreach (var article in run.Records)
        {
            await article.UpdateAsync(x => x.Set(a => a.Status, status));
        }
    }
}
