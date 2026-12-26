using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Magazine.Data;
using Magazine.Site;

namespace Magazine.Admin;

/// <summary>Pages such as "About us". People put them together from blocks, and drag them into the order of the menu.</summary>
public sealed class SitePageResource : Resource<SitePage>
{
    public override void Configure(ResourceBuilder<SitePage> r)
    {
        r.Label("Page").Menu(null, order: 2).Icon("file-text");
        r.Table(t => t
            .Column(p => p.Title).Strong().Searchable()
            .Column(p => p.Slug).Label("Address").Prefix("/")
            .Column(p => p.InMenu).Label("In the menu").Editable()
            .Reorder(p => p.Position));
        r.Form(f => f
            .Field(p => p.Title).OnChange(form =>
            {
                if (form.IsNew)
                {
                    form.Set(p => p.Slug, Slugs.Of(form.Get(p => p.Title)));
                }
            })
            .Field(p => p.Slug).Label("Address").Unique().Prefix("/")
            .Field(p => p.InMenu).Label("In the menu").Toggle()
            .Field(p => p.Blocks).Label("Content").Blocks(b => b
                .Add<TextBlock>("Text", "text", x => x.Field(y => y.Title).FullWidth().Field(y => y.Body).Label("Text").RichText())
                .Add<PictureBlock>("Picture", "image", x => x.Field(y => y.File).Label("Picture").Image(folder: SitePages.Pictures).Field(y => y.Caption))
                .Add<QuoteBlock>("Quote", "quote", x => x.Field(y => y.Text).LongText().Field(y => y.Name))
                .Add<LatestBlock>("Latest articles", "newspaper", x => x.Field(y => y.Title).Field(y => y.Count))));
        r.Action("Show on the site", a => a
            .Icon("external-link")
            .On(ActionPlace.Row | ActionPlace.Page)
            .Run(run => Task.FromResult<ActionResult?>(ActionResult.OpenPage($"/{run.Records[0].Get(p => p.Slug)}"))));
    }
}

public sealed class TagResource : Resource<Tag>
{
    public override void Configure(ResourceBuilder<Tag> r)
    {
        r.Menu(null, order: 3).Icon("tags").EditInPanel();
        r.Table(t => t
            .Column(x => x.Name).Strong().Searchable().Sortable()
            .Column(x => x.Articles.Count).Label("Articles")
            .DefaultSort(x => x.Name));
        r.Form(f => f.Field(x => x.Name).Unique().FullWidth());
    }
}

public sealed class AuthorResource : Resource<Author>
{
    public override void Configure(ResourceBuilder<Author> r)
    {
        r.Menu("Setup").Icon("feather").EditInPanel();
        r.Table(t => t
            .Column(a => a.Name).Strong().Searchable().Sortable().Description(a => a.About)
            .Column(a => a.Articles.Count).Label("Articles")
            .DefaultSort(a => a.Name));
        r.Form(f => f.Field(a => a.Name).FullWidth().Field(a => a.About).LongText().Help("One sentence below each article."));
    }
}
