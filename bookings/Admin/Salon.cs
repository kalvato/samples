using Bookings.Data;
using Kalvato;
using Kalvato.Resources;

namespace Bookings.Admin;

public sealed class ClientResource : Resource<Client>
{
    public override void Configure(ResourceBuilder<Client> r)
    {
        r.Menu(null, order: 2).Icon("users");

        r.Table(t => t
            .Column(c => c.Name).Strong().Searchable().Sortable()
            .Column(c => c.Phone).Searchable().Link(row => "tel:" + row.Get<string>("Phone")!.Replace(" ", ""), c => c.Phone)
            .Column(c => c.Email).Searchable()
            .Column(c => c.Appointments.Count).Label("Appointments")
            .DefaultSort(c => c.Name));

        r.Form(f => f
            .Field(c => c.Name)
            .Field(c => c.Phone)
            .Field(c => c.Email)
            .Field(c => c.Notes).LongText());

        r.Relation(c => c.Appointments, appointments => appointments.ReadOnly().Table(t => t
            .Column(a => a.StartsAt).Label("When")
            .Column(a => a.Service.Name).Label("Service")
            .Column(a => a.Stylist.Name).Label("Stylist")
            .Column(a => a.Status).Badge()
            .Column(a => a.Price).Money("EUR")
            .DefaultSort(a => a.StartsAt, descending: true)));
    }
}

public sealed class ServiceResource : Resource<Service>
{
    public override void Configure(ResourceBuilder<Service> r)
    {
        r.Menu("Salon").Icon("scissors").EditInPanel();

        r.Table(t => t
            .Column(s => s.Name).Strong().Sortable()
            .Column(s => s.Minutes).Suffix("min").Sortable()
            .Column(s => s.Price).Money("EUR").Sortable()
            .DefaultSort(s => s.Name));

        r.Form(f => f
            .Field(s => s.Name).FullWidth()
            .Field(s => s.Minutes).Step(5).Suffix("min")
            .Field(s => s.Price).Money("EUR"));
    }
}

public sealed class StylistResource : Resource<Stylist>
{
    public override void Configure(ResourceBuilder<Stylist> r)
    {
        r.Menu("Salon").Icon("contact").EditInPanel();

        r.Table(t => t
            .Column(s => s.Name).Strong().Sortable()
            .Column(s => s.Email)
            .Column(s => s.IsWorking).Label("Working").Editable()
            .DefaultSort(s => s.Name));

        r.Form(f => f
            .Field(s => s.Name)
            .Field(s => s.Email)
            .Field(s => s.IsWorking).Label("Working").Toggle());
    }
}
