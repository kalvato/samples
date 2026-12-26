using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;

namespace StockRoom.Data;

/// <summary>Why an amount changed.</summary>
public enum MovementKind
{
    [Choice(Tone = Tone.Success, Icon = "package-plus")]
    Delivery,

    [Choice(Tone = Tone.Info, Icon = "shopping-cart")]
    Sale,

    [Choice(Tone = Tone.Danger, Icon = "package-x")]
    Damaged,

    [Choice(Tone = Tone.Neutral, Icon = "clipboard-check")]
    Counted,
}

public class Category
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = "";

    public List<Product> Products { get; set; } = [];
}

public class Supplier
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(200), EmailAddress]
    public string Email { get; set; } = "";

    [MaxLength(30), Phone]
    public string? Phone { get; set; }

    /// <summary>How many days a delivery takes.</summary>
    [Range(0, 365)]
    public int DeliveryDays { get; set; }

    public List<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(20)]
    public string Sku { get; set; } = "";

    [MaxLength(200)]
    public string? Photo { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public int SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;

    /// <summary>What a customer pays.</summary>
    [Range(0, 100_000), Precision(12, 2)]
    public decimal Price { get; set; }

    /// <summary>What the supplier asks.</summary>
    [Range(0, 100_000), Precision(12, 2)]
    public decimal Cost { get; set; }

    [Range(0, 1_000_000)]
    public int Stock { get; set; }

    /// <summary>At this amount, it is time to order again.</summary>
    [Range(0, 1_000_000)]
    public int ReorderAt { get; set; }

    /// <summary>How many there are above that amount. The database calculates it, so that lists can filter by it.</summary>
    public int Spare { get; private set; }

    [MaxLength(20)]
    public string? Shelf { get; set; }

    public bool IsForSale { get; set; } = true;

    public List<Movement> Movements { get; set; } = [];
}

/// <summary>One change of an amount. The panel writes these by itself.</summary>
public class Movement
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public DateTimeOffset At { get; set; }

    public MovementKind Kind { get; set; }

    /// <summary>Below zero when something left the shelf.</summary>
    public int Change { get; set; }

    /// <summary>The amount afterwards.</summary>
    public int Stock { get; set; }

    [MaxLength(120)]
    public string? By { get; set; }

    [MaxLength(200)]
    public string? Note { get; set; }
}
