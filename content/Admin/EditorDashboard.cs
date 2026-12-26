using Kalvato.Dashboards;
using Magazine.Data;

namespace Magazine.Admin;

public sealed class EditorDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Number<Article>("Online", w => w.Where(_ => a => a.Status == ArticleStatus.Published && a.PublishAt <= DateTimeOffset.UtcNow).Icon("globe").Link("Open the list", "articles?tab=online"))
        .Number<Article>("Planned", w => w.Where(_ => a => a.Status == ArticleStatus.Published && a.PublishAt > DateTimeOffset.UtcNow).Icon("calendar-clock").Link("Open the calendar", "articles?tab=planned&view=calendar"))
        .Number<Article>("To review", w => w.Where(a => a.Status == ArticleStatus.Review).Icon("eye").Link("Open the list", "articles?tab=to-review"))
        .Number<Article>("Drafts", w => w.Where(a => a.Status == ArticleStatus.Draft).Icon("pencil-line").Link("Open the list", "articles?tab=drafts"))
        .Table<Article>("Goes online next", t => t
            .Column(a => a.Title).Column(a => a.Author.Name).Label("Author").Column(a => a.PublishAt).Label("Goes online").Ago()
            .DefaultSort(a => a.PublishAt).Empty("Nothing is planned."), w => w.Where(_ => a => a.Status == ArticleStatus.Published && a.PublishAt > DateTimeOffset.UtcNow).Rows(5))
        .Chart<Article>("Articles by author", w => w.By(a => a.Author.Name).Bar());
}
