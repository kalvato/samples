using Bookings.Data;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Admin;

public sealed class AppointmentResource : Resource<Appointment>
{
    public override void Configure(ResourceBuilder<Appointment> r)
    {
        r.Menu(null, order: 1).Icon("calendar-days").Title(a => a.Client.Name);
        r.MenuBadge(a => a.Status == AppointmentStatus.Booked, Tone.Warning);

        r.Table(t => t
            // Opens as a calendar. Drag an appointment to another day to move it.
            .Calendar(a => a.StartsAt, first: true)
            .Column(a => a.StartsAt).Label("When").Sortable()
            .Column(a => a.Client.Name).Label("Client").Strong().Searchable().Sortable().Description(a => a.Client.Phone)
            .Column(a => a.Service.Name).Label("Service")
            .Column(a => a.Stylist.Name).Label("Stylist").Sortable()
            .Column(a => a.Status).Badge()
            .Column(a => a.Price).Money("EUR").Total()
            .Filter(a => a.Stylist)
            .Filter(a => a.Service)
            .Filter(a => a.Status)
            .Filter(a => a.StartsAt, "When")
            .Tab("All")
            .Tab("To confirm", _ => a => a.Status == AppointmentStatus.Booked, "clock", Tone.Warning)
            .Tab("Coming up", _ => a => a.StartsAt >= DateTimeOffset.UtcNow && a.Status != AppointmentStatus.Cancelled, "calendar-check", Tone.Primary)
            .RowTone(row => row.Get<AppointmentStatus>("Status") switch
            {
                AppointmentStatus.Booked => Tone.Warning,
                AppointmentStatus.Done => Tone.Success,
                AppointmentStatus.Missed or AppointmentStatus.Cancelled => Tone.Danger,
                _ => null,
            }, a => a.Status)
            .DefaultSort(a => a.StartsAt, descending: true));

        r.Form(f => f
            .Field(a => a.Client).Select(canCreate: true)
            .Field(a => a.Service)
            .Field(a => a.Stylist).Options<Stylist>(_ => s => s.IsWorking)
            .Field(a => a.StartsAt).Label("When").Default(_ => NextHour())
            .Field(a => a.Notes).LongText());

        r.View(v => v
            .Section("Appointment", s => s
                .Entry(a => a.Status, e => e.Badge())
                .Entry(a => a.StartsAt, e => e.Label("Starts"))
                .Entry(a => a.EndsAt, e => e.Label("Ends"))
                .Entry(a => a.Service.Name, e => e.Label("Service"))
                .Entry(a => a.Stylist.Name, e => e.Label("Stylist"))
                .Entry(a => a.Price, e => e.Money("EUR")), columns: 3)
            .Section("Client", s => s
                .Entry(a => a.Client.Name, e => e.Label("Name"))
                .Entry(a => a.Client.Phone, e => e.Label("Phone"))
                .Entry(a => a.Notes), columns: 3));

        // These rules hold for the form and for dragging alike.
        r.Validate(async (appointment, ctx) =>
        {
            if (appointment.Status is not (AppointmentStatus.Booked or AppointmentStatus.Confirmed))
            {
                return null;
            }

            var db = ctx.Get<BookingsDb>();
            var minutes = await db.Services.Where(s => s.Id == appointment.ServiceId).Select(s => s.Minutes).FirstOrDefaultAsync();
            var (start, end) = (appointment.StartsAt, appointment.StartsAt.AddMinutes(minutes));
            var problem = OpeningHours.Check(start, end);
            if (problem is null)
            {
                var other = await db.Appointments
                    .Where(a => a.Id != appointment.Id && a.StylistId == appointment.StylistId && a.StartsAt < end && a.EndsAt > start)
                    .Where(a => a.Status != AppointmentStatus.Cancelled)
                    .Select(a => new { Stylist = a.Stylist.Name, Client = a.Client.Name })
                    .FirstOrDefaultAsync();
                problem = other is null ? null : $"{other.Stylist} is busy with {other.Client} at that time.";
            }

            return problem is null ? null : new Dictionary<string, string[]> { ["StartsAt"] = [problem] };
        });

        r.BeforeSave(async change =>
        {
            if (change.IsNew)
            {
                change.Set(a => a.BookedAt, DateTimeOffset.UtcNow);
            }

            if (change.IsNew || change.HasChanged(a => a.StartsAt) || change.HasChanged(a => a.ServiceId))
            {
                var id = change.Get(a => a.ServiceId);
                var service = await change.Context.Get<BookingsDb>().Services.AsNoTracking().SingleAsync(s => s.Id == id);
                change.Set(a => a.EndsAt, change.Get(a => a.StartsAt).AddMinutes(service.Minutes));
                if (change.IsNew || change.HasChanged(a => a.ServiceId))
                {
                    change.Set(a => a.Price, service.Price);
                }
            }
        });

        AddStep(r, "Confirm", "calendar-check", AppointmentStatus.Confirmed, _ => a => a.Status == AppointmentStatus.Booked);
        AddStep(r, "Done", "check", AppointmentStatus.Done, _ => a => a.Status == AppointmentStatus.Confirmed && a.StartsAt <= DateTimeOffset.UtcNow);
        AddStep(r, "Did not come", "user-x", AppointmentStatus.Missed, _ => a => a.Status == AppointmentStatus.Confirmed && a.StartsAt <= DateTimeOffset.UtcNow);
        AddStep(r, "Cancel", "ban", AppointmentStatus.Cancelled, _ => a => a.StartsAt > DateTimeOffset.UtcNow && a.Status != AppointmentStatus.Cancelled, "Cancel this appointment? The time becomes free again.");
    }

    private static void AddStep(
        ResourceBuilder<Appointment> r, string label, string icon, AppointmentStatus next,
        Func<KalvatoContext, System.Linq.Expressions.Expression<Func<Appointment, bool>>> when, string? question = null) =>
        r.Action(label, a =>
        {
            a.Icon(icon).When(when).Run(async run =>
            {
                foreach (var appointment in run.Records)
                {
                    await appointment.UpdateAsync(x => x.Set(y => y.Status, next));
                }
            });
            if (question is not null)
            {
                a.Tone(Tone.Danger).Confirm(question);
            }
        });

    private static DateTimeOffset NextHour()
    {
        var now = DateTimeOffset.UtcNow;
        return now.AddTicks(TimeSpan.TicksPerHour - (now.Ticks % TimeSpan.TicksPerHour));
    }
}
