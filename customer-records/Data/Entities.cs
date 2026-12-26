using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;

namespace CustomerRecords.Data;

public enum Stage
{
    [Choice(Tone = Tone.Info, Icon = "sprout")]
    Lead,

    [Choice(Tone = Tone.Success, Icon = "check")]
    Active,

    [Choice(Label = "At risk", Tone = Tone.Warning, Icon = "triangle-alert")]
    AtRisk,

    [Choice(Tone = Tone.Neutral, Icon = "archive")]
    Former,
}

public enum ConversationKind
{
    [Choice(Icon = "phone")]
    Call,

    [Choice(Icon = "users")]
    Meeting,

    [Choice(Icon = "mail")]
    Email,
}

/// <summary>Somebody who works with the panel.</summary>
public class TeamMember
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    /// <summary>The user of your sign-in that belongs to this person.</summary>
    [Required, MaxLength(100)]
    public string UserId { get; set; } = "";

    public List<Customer> Customers { get; set; } = [];
}

public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    public Stage Stage { get; set; }

    [MaxLength(60)]
    public string? Industry { get; set; }

    [MaxLength(200), Url]
    public string? Website { get; set; }

    [MaxLength(30), Phone]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(80)]
    public string? City { get; set; }

    [MaxLength(60)]
    public string? Country { get; set; }

    /// <summary>Short words, separated by commas.</summary>
    [MaxLength(300)]
    public string? Tags { get; set; }

    /// <summary>The names of the uploaded files, separated by commas.</summary>
    public string? Files { get; set; }

    public int? OwnerId { get; set; }

    /// <summary>Who looks after this customer.</summary>
    public TeamMember? Owner { get; set; }

    public DateTimeOffset AddedAt { get; set; }

    public DateTimeOffset? LastContactAt { get; set; }

    public DateOnly? NextContactOn { get; set; }

    public List<Contact> Contacts { get; set; } = [];

    public List<Conversation> Conversations { get; set; } = [];
}

/// <summary>A person at a customer.</summary>
public class Contact
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [MaxLength(80)]
    public string? Role { get; set; }

    [Required, MaxLength(200), EmailAddress]
    public string Email { get; set; } = "";

    [MaxLength(30), Phone]
    public string? Phone { get; set; }
}

public class Conversation
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public ConversationKind Kind { get; set; }

    public DateTimeOffset At { get; set; }

    [Required, MaxLength(120)]
    public string By { get; set; } = "";

    [Required, MaxLength(1000)]
    public string Summary { get; set; } = "";
}
