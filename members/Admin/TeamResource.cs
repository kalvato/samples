using Kalvato;
using Kalvato.Resources;
using Members.Data;

namespace Members.Admin;

/// <summary>Who belongs where. Everybody sees the teams, and the office drags them into place.</summary>
public sealed class TeamResource : Resource<Team>
{
    public override void Configure(ResourceBuilder<Team> r)
    {
        r.Menu(null, order: 2).Icon("network");
        r.Policy(Ability.Create, Rules.Office);
        r.Policy(Ability.Update, Rules.Office);
        r.Policy(Ability.Delete, Rules.Office);

        r.Table(t => t
            .Column(x => x.Name).Strong().Searchable()
            .Column(x => x.Lead!.Name).Label("Led by")
            .Column(x => x.MeetsAt).Label("Meets").Hidden()
            .Column(x => x.People.Count).Label("People")
            .Tree(x => x.Parent, first: true)
            .Reorder(x => x.Position));
        r.Form(f => f
            .Field(x => x.Name).Unique()
            .Field(x => x.Parent).Label("Part of")
            .Field(x => x.Lead).Label("Led by").Help("Sees the people of this team, and of the teams right below it.")
            .Field(x => x.MeetsAt).Label("Meets").Placeholder("Tuesday, 19:00"));
        r.View(v => v.Section("Team", s => s
            .Entry(x => x.Lead!.Name, e => e.Label("Led by"))
            .Entry(x => x.Parent!.Name, e => e.Label("Part of"))
            .Entry(x => x.MeetsAt, e => e.Label("Meets")), columns: 3));
        r.Relation(x => x.People);
    }
}
