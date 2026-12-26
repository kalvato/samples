using Bookings.Data;
using Kalvato.Dashboards;

namespace Bookings.Admin;

public sealed class SalonDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Period(30)
        .Number<Appointment>("Income", w => w.Sum(a => a.Price).Where(a => a.Status == AppointmentStatus.Done).On(a => a.StartsAt).Money("EUR").Icon("banknote"))
        .Number<Appointment>("Appointments done", w => w.Where(a => a.Status == AppointmentStatus.Done).On(a => a.StartsAt).Icon("check"))
        .Number<Appointment>("Did not come", w => w.Where(a => a.Status == AppointmentStatus.Missed).On(a => a.StartsAt).LowerIsBetter().Icon("user-x"))
        .Number<Appointment>("To confirm", w => w.Where(a => a.Status == AppointmentStatus.Booked).Icon("clock").Link("Open the list", "appointments?view=table&tab=to-confirm"))
        .Table<Appointment>("Next appointments", t => t
            .Column(a => a.StartsAt).Label("When").Column(a => a.Client.Name).Label("Client").Column(a => a.Service.Name).Label("Service").Column(a => a.Stylist.Name).Label("Stylist")
            .DefaultSort(a => a.StartsAt), w => w.Where(_ => a => a.StartsAt >= DateTimeOffset.UtcNow && a.Status != AppointmentStatus.Cancelled).Rows(6))
        .Chart<Appointment>("Income by stylist", w => w.Sum(a => a.Price).Where(a => a.Status == AppointmentStatus.Done).On(a => a.StartsAt).By(a => a.Stylist.Name).Money("EUR"))
        .Chart<Appointment>("Busy days", w => w.Where(a => a.Status == AppointmentStatus.Done).On(a => a.StartsAt).Heatmap())
        .Chart<Appointment>("Favorite services", w => w.On(a => a.StartsAt).By(a => a.Service.Name, 6));
}
