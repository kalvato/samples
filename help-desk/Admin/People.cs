using HelpDesk.Data;
using Kalvato;
using Kalvato.Resources;

namespace HelpDesk.Admin;

public sealed class CustomerResource : Resource<Customer>
{
    public override void Configure(ResourceBuilder<Customer> r)
    {
        r.Menu(null, order: 2).Icon("users");

        r.Table(t => t
            .Column(c => c.Name).Strong().Searchable().Sortable()
            .Column(c => c.Company).Searchable().Sortable()
            .Column(c => c.Email).Searchable().Link(row => "mailto:" + row.Get<string>("Email"), c => c.Email)
            .Column(c => c.Tickets.Count).Label("Tickets")
            .DefaultSort(c => c.Name));

        r.Form(f => f
            .Field(c => c.Name)
            .Field(c => c.Email).Unique()
            .Field(c => c.Company));

        r.Relation(c => c.Tickets, tickets => tickets.ReadOnly().Table(t => t
            .Column(x => x.Subject).Strong()
            .Column(x => x.Status).Badge()
            .Column(x => x.Priority).Badge()
            .Column(x => x.CreatedAt).Label("Created")
            .DefaultSort(x => x.CreatedAt, descending: true)));
    }
}

public sealed class TeamMemberResource : Resource<TeamMember>
{
    public override void Configure(ResourceBuilder<TeamMember> r)
    {
        r.Label("Team member", "Team").Menu(null, order: 3).Icon("headset").EditInPanel();

        r.Table(t => t
            .Column(m => m.Name).Strong().Sortable()
            .Column(m => m.Tickets.Count).Label("Tickets")
            .DefaultSort(m => m.Name));

        r.Form(f => f
            .Field(m => m.Name)
            .Field(m => m.UserId).Label("User id").Help("The id of this person in your sign-in."));
    }
}
