using Microsoft.EntityFrameworkCore;

namespace Magazine.Data;

public class MagazineDb(DbContextOptions<MagazineDb> options) : DbContext(options)
{
    public DbSet<Article> Articles => Set<Article>();

    public DbSet<Author> Authors => Set<Author>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<SitePage> SitePages => Set<SitePage>();

    /// <summary>Only for the sample data. See SampleData.cs.</summary>
    public DbSet<SampleClock> SampleClocks => Set<SampleClock>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Tag>().HasIndex(t => t.Name).IsUnique();
        model.Entity<SitePage>().HasIndex(p => p.Slug).IsUnique();
        model.Entity<Article>(article =>
        {
            article.HasIndex(a => a.Slug).IsUnique();
            article.HasIndex(a => a.PublishAt);
            article.HasOne(a => a.Author).WithMany(a => a.Articles).OnDelete(DeleteBehavior.Restrict);
            article.HasMany(a => a.Tags).WithMany(t => t.Articles).UsingEntity("ArticleTag");
        });
    }
}
