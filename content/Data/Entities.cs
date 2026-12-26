using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;

namespace Magazine.Data;

public enum ArticleStatus
{
    [Choice(Tone = Tone.Neutral, Icon = "pencil-line")]
    Draft,

    [Choice(Label = "To review", Tone = Tone.Warning, Icon = "eye")]
    Review,

    [Choice(Tone = Tone.Success, Icon = "globe")]
    Published,
}

public class Author
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [MaxLength(300)]
    public string? About { get; set; }

    public List<Article> Articles { get; set; } = [];
}

public class Tag
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Name { get; set; } = "";

    public List<Article> Articles { get; set; } = [];
}

public class Article
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = "";

    /// <summary>The last part of the address, such as "first-tomatoes".</summary>
    [Required, MaxLength(150), RegularExpression("[a-z0-9]+(-[a-z0-9]+)*", ErrorMessage = "Use small letters, digits and hyphens.")]
    public string Slug { get; set; } = "";

    [Required, MaxLength(300)]
    public string Summary { get; set; } = "";

    [MaxLength(200)]
    public string? Cover { get; set; }

    /// <summary>HTML from the text editor.</summary>
    public string? Body { get; set; }

    public int AuthorId { get; set; }

    public Author Author { get; set; } = null!;

    public ArticleStatus Status { get; set; }

    /// <summary>From this moment on, readers can see a published article.</summary>
    public DateTimeOffset? PublishAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<Tag> Tags { get; set; } = [];
}

/// <summary>A page that is put together from blocks, such as "About us".</summary>
public class SitePage
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Title { get; set; } = "";

    /// <summary>The address, such as "about".</summary>
    [Required, MaxLength(100), RegularExpression("[a-z0-9]+(-[a-z0-9]+)*", ErrorMessage = "Use small letters, digits and hyphens.")]
    public string Slug { get; set; } = "";

    /// <summary>The blocks, as JSON.</summary>
    public string? Blocks { get; set; }

    public bool InMenu { get; set; } = true;

    /// <summary>The place in the menu of the site.</summary>
    public int Position { get; set; }
}

/// <summary>What people can change under "Site settings". Kalvato keeps it.</summary>
public sealed class SiteSettings
{
    [Required, MaxLength(80)]
    public string Name { get; set; } = "The Kitchen Garden";

    [MaxLength(150)]
    public string? Tagline { get; set; } = "Growing food, and cooking what you grow";

    [MaxLength(300)]
    public string? Footer { get; set; } = "Written by people with soil under their nails.";
}
