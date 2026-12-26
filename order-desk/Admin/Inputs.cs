using System.ComponentModel.DataAnnotations;
using OrderDesk.Data;

namespace OrderDesk.Admin;

/// <summary>What the button "Record payment" asks for.</summary>
public sealed class PaymentInput
{
    public PaymentMethod Method { get; set; }

    [Range(0.01, 1_000_000)]
    public decimal? Amount { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }
}

/// <summary>What the button "Ship" asks for.</summary>
public sealed class ShipmentInput
{
    [Required, MaxLength(60)]
    public string Carrier { get; set; } = "";

    [MaxLength(60)]
    public string? TrackingNumber { get; set; }
}

/// <summary>What the button "Cancel order" asks for.</summary>
public sealed class CancelInput
{
    [Required, MaxLength(200)]
    public string Reason { get; set; } = "";
}
