using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;

namespace HelpDesk.Data;

/// <summary>The columns of the board, from left to right.</summary>
public enum TicketStatus
{
    [Choice(Tone = Tone.Warning, Icon = "inbox")]
    New,

    [Choice(Label = "In progress", Tone = Tone.Primary, Icon = "circle-dot")]
    InProgress,

    [Choice(Label = "Waiting for customer", Tone = Tone.Neutral, Icon = "hourglass")]
    Waiting,

    [Choice(Tone = Tone.Success, Icon = "circle-check")]
    Solved,
}

public enum TicketPriority
{
    [Choice(Tone = Tone.Neutral, Icon = "arrow-down")]
    Low,

    [Choice(Tone = Tone.Info, Icon = "minus")]
    Normal,

    [Choice(Tone = Tone.Warning, Icon = "arrow-up")]
    High,

    [Choice(Tone = Tone.Danger, Icon = "flame")]
    Urgent,
}

public enum TicketTopic
{
    Question,
    Problem,
    Billing,
    Idea,
}

public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(200), EmailAddress]
    public string Email { get; set; } = "";

    [MaxLength(120)]
    public string? Company { get; set; }

    public List<Ticket> Tickets { get; set; } = [];
}

/// <summary>Somebody who answers tickets.</summary>
public class TeamMember
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = "";

    /// <summary>The id of this person in your sign-in. "Assign to me" and the tab "Mine" use it.</summary>
    [MaxLength(100)]
    public string? UserId { get; set; }

    public List<Ticket> Tickets { get; set; } = [];
}

public class Ticket
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Subject { get; set; } = "";

    [Required, MaxLength(4000)]
    public string Description { get; set; } = "";

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public int? AssigneeId { get; set; }

    public TeamMember? Assignee { get; set; }

    public TicketStatus Status { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Normal;

    public TicketTopic Topic { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When it should be solved. It follows from the priority.</summary>
    public DateTimeOffset DueAt { get; set; }

    public DateTimeOffset? SolvedAt { get; set; }

    public List<Reply> Replies { get; set; } = [];
}

public class Reply
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Author { get; set; } = "";

    [Required, MaxLength(4000)]
    public string Text { get; set; } = "";

    public DateTimeOffset SentAt { get; set; }
}
