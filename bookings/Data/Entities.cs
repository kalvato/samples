using System.ComponentModel.DataAnnotations;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Data;

public enum AppointmentStatus
{
    [Choice(Tone = Tone.Warning, Icon = "clock")]
    Booked,

    [Choice(Tone = Tone.Primary, Icon = "calendar-check")]
    Confirmed,

    [Choice(Tone = Tone.Success, Icon = "check")]
    Done,

    [Choice(Label = "Did not come", Tone = Tone.Danger, Icon = "user-x")]
    Missed,

    [Choice(Tone = Tone.Neutral, Icon = "x")]
    Cancelled,
}

public class Client
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(30), Phone]
    public string Phone { get; set; } = "";

    [MaxLength(200), EmailAddress]
    public string? Email { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public List<Appointment> Appointments { get; set; } = [];
}

public class Service
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = "";

    [Range(5, 480)]
    public int Minutes { get; set; } = 30;

    [Range(0, 10_000), Precision(9, 2)]
    public decimal Price { get; set; }
}

public class Stylist
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Name { get; set; } = "";

    [MaxLength(200), EmailAddress]
    public string? Email { get; set; }

    public bool IsWorking { get; set; } = true;

    public List<Appointment> Appointments { get; set; } = [];
}

public class Appointment
{
    public int Id { get; set; }

    public int ClientId { get; set; }

    public Client Client { get; set; } = null!;

    public int ServiceId { get; set; }

    public Service Service { get; set; } = null!;

    public int StylistId { get; set; }

    public Stylist Stylist { get; set; } = null!;

    public DateTimeOffset StartsAt { get; set; }

    /// <summary>The start and the length of the service. The panel keeps it up to date.</summary>
    public DateTimeOffset EndsAt { get; set; }

    public AppointmentStatus Status { get; set; }

    /// <summary>The price on the day of the booking.</summary>
    [Precision(9, 2)]
    public decimal Price { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public DateTimeOffset BookedAt { get; set; }
}
