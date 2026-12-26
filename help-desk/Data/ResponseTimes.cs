namespace HelpDesk.Data;

public static class ResponseTimes
{
    /// <summary>How long the team has to solve a ticket.</summary>
    public static TimeSpan Of(TicketPriority priority) => priority switch
    {
        TicketPriority.Urgent => TimeSpan.FromHours(4),
        TicketPriority.High => TimeSpan.FromHours(24),
        TicketPriority.Normal => TimeSpan.FromDays(3),
        _ => TimeSpan.FromDays(7),
    };
}
