using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;

namespace CustomerPortal.Data;

public enum ProjectStatus
{
    [Choice(Tone = Tone.Neutral, Icon = "calendar")]
    Planned,

    [Choice(Label = "In progress", Tone = Tone.Info, Icon = "loader")]
    InProgress,

    [Choice(Label = "Waiting for you", Tone = Tone.Warning, Icon = "message-circle-question")]
    Waiting,

    [Choice(Tone = Tone.Success, Icon = "check")]
    Done,
}

public enum RequestStatus
{
    [Choice(Tone = Tone.Warning, Icon = "inbox")]
    New,

    [Choice(Tone = Tone.Success, Icon = "check")]
    Answered,
}

public enum InvoiceStatus
{
    [Choice(Tone = Tone.Info, Icon = "clock")]
    Open,

    [Choice(Tone = Tone.Success, Icon = "check")]
    Paid,
}

/// <summary>A company that the studio works for. In the portal, everything belongs to one of these.</summary>
public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [MaxLength(80)]
    public string? City { get; set; }

    public List<CustomerUser> Users { get; set; } = [];

    public List<Project> Projects { get; set; } = [];
}

/// <summary>Somebody who may open the portal of a customer. The same person can be here for several customers.</summary>
public class CustomerUser
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    /// <summary>The identifier that your sign-in gives to this person.</summary>
    [Required, MaxLength(100)]
    public string UserId { get; set; } = "";
}

public class Project
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    [Required, MaxLength(150)]
    public string Name { get; set; } = "";

    [MaxLength(1000)]
    public string? Summary { get; set; }

    public ProjectStatus Status { get; set; }

    public DateOnly DueOn { get; set; }

    /// <summary>Uploaded files, separated by commas. Customers can download them.</summary>
    [MaxLength(2000)]
    public string? Files { get; set; }

    /// <summary>Customers never see this.</summary>
    public decimal Budget { get; set; }

    /// <summary>Customers never see this.</summary>
    [MaxLength(1000)]
    public string? InternalNotes { get; set; }
}

public class Request
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public int? ProjectId { get; set; }

    public Project? Project { get; set; }

    [Required, MaxLength(150)]
    public string Subject { get; set; } = "";

    [Required, MaxLength(2000)]
    public string Message { get; set; } = "";

    [MaxLength(200)]
    public string? Attachment { get; set; }

    [MaxLength(120)]
    public string? SentBy { get; set; }

    /// <summary>The identifier of the person who sent it, so that the answer reaches the right inbox.</summary>
    [MaxLength(100)]
    public string? SentById { get; set; }

    public DateTimeOffset SentAt { get; set; }

    public RequestStatus Status { get; set; }

    [MaxLength(2000)]
    public string? Answer { get; set; }
}

public class Invoice
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Number { get; set; } = "";

    [Required, MaxLength(200)]
    public string Description { get; set; } = "";

    public decimal Amount { get; set; }

    public DateOnly IssuedOn { get; set; }

    public DateOnly DueOn { get; set; }

    public InvoiceStatus Status { get; set; }
}
