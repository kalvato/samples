using System.ComponentModel.DataAnnotations;
using CustomerRecords.Data;

namespace CustomerRecords.Admin;

/// <summary>What the button "Log a conversation" asks for.</summary>
public sealed class ConversationInput
{
    public ConversationKind Kind { get; set; }

    [Required, MaxLength(1000)]
    public string Summary { get; set; } = "";

    public DateOnly? NextContactOn { get; set; }
}

/// <summary>What the button "Hand over" asks for.</summary>
public sealed class HandOverInput
{
    [Required]
    public string Colleague { get; set; } = "";

    [MaxLength(300)]
    public string? Message { get; set; }
}
