namespace Bookings.Data;

/// <summary>When the salon is open, in the time zone of the server. The database keeps every time in UTC.</summary>
public static class OpeningHours
{
    public static readonly TimeOnly Opens = new(9, 0);

    public static readonly TimeOnly Closes = new(18, 0);

    /// <summary>Says why an appointment does not fit, or null when it does.</summary>
    public static string? Check(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var (start, end) = (ToLocal(startsAt), ToLocal(endsAt));
        return start.DayOfWeek == DayOfWeek.Sunday ? "The salon is closed on Sundays."
            : TimeOnly.FromDateTime(start) < Opens || end > start.Date + Closes.ToTimeSpan() ? $"The salon is open from {Opens:HH:mm} to {Closes:HH:mm}."
            : null;
    }

    public static DateTime ToLocal(DateTimeOffset moment) => moment.LocalDateTime;

    public static DateTimeOffset ToUtc(DateTime local) => new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Local)).ToUniversalTime();
}
