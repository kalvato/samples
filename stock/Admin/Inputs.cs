using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;
using StockRoom.Data;

namespace StockRoom.Admin;

/// <summary>What the button "Receive" asks for.</summary>
public sealed class DeliveryInput
{
    [Range(1, 100_000)]
    public int Amount { get; set; }

    [MaxLength(200)]
    public string? Note { get; set; }
}

/// <summary>What the button "Take out" asks for.</summary>
public sealed class TakeOutInput
{
    [Range(1, 100_000)]
    public int Amount { get; set; } = 1;

    public TakeOutReason Reason { get; set; }

    [MaxLength(200)]
    public string? Note { get; set; }
}

public enum TakeOutReason
{
    [Choice(Icon = "shopping-cart")]
    Sale,

    [Choice(Icon = "package-x")]
    Damaged,
}

/// <summary>What the button "Change prices" asks for.</summary>
public sealed class PriceInput
{
    [Range(-90, 200)]
    public decimal Percent { get; set; }
}
