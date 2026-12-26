using System.ComponentModel.DataAnnotations;

namespace Magazine.Admin;

// The parts that a page can have. Each one is a small form in the panel, and Site/Html.cs shows it to readers.

public sealed class TextBlock
{
    [MaxLength(150)]
    public string? Title { get; set; }

    [Required]
    public string Body { get; set; } = "";
}

public sealed class PictureBlock
{
    [Required]
    public string File { get; set; } = "";

    [MaxLength(200)]
    public string? Caption { get; set; }
}

public sealed class QuoteBlock
{
    [Required, MaxLength(400)]
    public string Text { get; set; } = "";

    [MaxLength(100)]
    public string? Name { get; set; }
}

public sealed class LatestBlock
{
    [MaxLength(150)]
    public string? Title { get; set; } = "Latest articles";

    [Range(1, 12)]
    public int Count { get; set; } = 3;
}
