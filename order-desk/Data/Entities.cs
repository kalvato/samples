using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;

namespace OrderDesk.Data;

/// <summary>The steps of an order. The buttons in OrderResource.cs move it from one to the next.</summary>
public enum OrderStatus
{
    [Choice(Label = "To pay", Tone = Tone.Warning, Icon = "clock")]
    New,

    [Choice(Label = "To pack", Tone = Tone.Info, Icon = "credit-card")]
    Paid,

    [Choice(Label = "To ship", Tone = Tone.Info, Icon = "package-check")]
    Packed,

    [Choice(Label = "On the way", Tone = Tone.Primary, Icon = "truck")]
    Shipped,

    [Choice(Tone = Tone.Success, Icon = "check")]
    Delivered,

    [Choice(Tone = Tone.Neutral, Icon = "x")]
    Cancelled,
}

public enum ShippingMethod
{
    Standard,
    Express,

    [Choice(Label = "Pick up")]
    PickUp,
}

public enum PaymentMethod
{
    Card,

    [Choice(Label = "Bank transfer")]
    BankTransfer,

    Cash,
}

public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(200), EmailAddress]
    public string Email { get; set; } = "";

    [MaxLength(30), Phone]
    public string? Phone { get; set; }

    [Required, MaxLength(200)]
    public string Address { get; set; } = "";

    [Required, MaxLength(80)]
    public string City { get; set; } = "";

    public List<Order> Orders { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(20)]
    public string Sku { get; set; } = "";

    [Range(0, 100_000), Precision(12, 2)]
    public decimal Price { get; set; }

    public bool IsForSale { get; set; } = true;
}

public class Order
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string Number { get; set; } = "";

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public OrderStatus Status { get; set; }

    public DateTimeOffset PlacedAt { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public ShippingMethod ShippingMethod { get; set; }

    [Range(0, 10_000), Precision(12, 2)]
    public decimal ShippingCost { get; set; }

    /// <summary>The sum of the lines. The panel keeps it up to date.</summary>
    [Precision(12, 2)]
    public decimal Subtotal { get; set; }

    /// <summary>The lines and the shipping together.</summary>
    [Precision(12, 2)]
    public decimal Total { get; set; }

    /// <summary>What the customer has paid so far.</summary>
    [Precision(12, 2)]
    public decimal PaidAmount { get; set; }

    [MaxLength(60)]
    public string? Carrier { get; set; }

    [MaxLength(60)]
    public string? TrackingNumber { get; set; }

    public DateTimeOffset? ShippedAt { get; set; }

    public DateTimeOffset? DeliveredAt { get; set; }

    public List<OrderLine> Lines { get; set; } = [];

    public List<Payment> Payments { get; set; } = [];
}

public class OrderLine
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    [Range(1, 1000)]
    public int Quantity { get; set; }

    [Range(0, 100_000), Precision(12, 2)]
    public decimal UnitPrice { get; set; }
}

public class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public PaymentMethod Method { get; set; }

    /// <summary>Money that went back to the customer is below zero.</summary>
    [Precision(12, 2)]
    public decimal Amount { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }
}
