using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;

namespace Members.Data;

public enum PersonKind
{
    [Choice(Tone = Tone.Info, Icon = "user-round")]
    Member,

    [Choice(Tone = Tone.Primary, Icon = "id-card")]
    Staff,

    [Choice(Tone = Tone.Success, Icon = "heart-handshake")]
    Volunteer,
}

/// <summary>A part of the club. Teams can hold other teams.</summary>
public class Team
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = "";

    public int? ParentId { get; set; }

    public Team? Parent { get; set; }

    /// <summary>The place among the teams next to it.</summary>
    public int Position { get; set; }

    /// <summary>Whoever leads a team sees its people, and those of the teams right below it.</summary>
    public int? LeadId { get; set; }

    public Person? Lead { get; set; }

    [MaxLength(120)]
    public string? MeetsAt { get; set; }

    public List<Person> People { get; set; } = [];
}

public class Person
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    /// <summary>The same address as the account, for people who can sign in.</summary>
    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = "";

    [Phone, MaxLength(40)]
    public string? Phone { get; set; }

    public PersonKind Kind { get; set; }

    /// <summary>What the person does, such as "Goalkeeper" or "Trainer".</summary>
    [MaxLength(80)]
    public string? Role { get; set; }

    public int TeamId { get; set; }

    public Team Team { get; set; } = null!;

    public DateOnly JoinedOn { get; set; }

    public DateOnly? LeftOn { get; set; }

    /// <summary>Only the office sees this.</summary>
    [Range(0, 100_000)]
    public decimal? MonthlyPay { get; set; }

    /// <summary>Only the office sees this.</summary>
    [MaxLength(1000)]
    public string? PrivateNotes { get; set; }
}
