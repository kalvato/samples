using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Members.Data;

namespace Members.Admin;

/// <summary>What the button "Move to a team" asks for.</summary>
public sealed class MoveInput
{
    [Required]
    public int? Team { get; set; }
}

public sealed class PersonResource : Resource<Person>
{
    public override void Configure(ResourceBuilder<Person> r)
    {
        r.Label("Person", "People").Menu(null, order: 1).Icon("users").Title(p => p.Name);

        // Who sees whom: the office sees everybody, and trainers see the teams that they lead.
        r.Scope(Visible);

        // Who sees what: these two values are hidden everywhere from everybody else, also in exports and filters.
        r.Restrict(p => p.MonthlyPay, Rules.Office);
        r.Restrict(p => p.PrivateNotes, Rules.Office);

        // Who does what: trainers can correct a phone number, but not move people around.
        r.Policy(Ability.Create, Rules.Office);
        r.Policy(Ability.Delete, Rules.Office);
        r.Policy(Ability.Export, Rules.Office);
        r.RestrictEdit(p => p.Email, Rules.Office);
        r.RestrictEdit(p => p.Kind, Rules.Office);
        r.RestrictEdit(p => p.Team, Rules.Office);
        r.RestrictEdit(p => p.JoinedOn, Rules.Office);
        r.RestrictEdit(p => p.LeftOn, Rules.Office);

        r.Table(t => t
            .Column(p => p.Name).Strong().Searchable().Sortable().Description(p => p.Role)
            .Column(p => p.Kind).Badge().Sortable()
            .Column(p => p.Team.Name).Label("Team").Sortable()
            .Column(p => p.Email).Copyable().Searchable()
            .Column(p => p.JoinedOn).Label("Joined").Sortable()
            .Column(p => p.MonthlyPay).Label("Pay").Money("EUR").Sortable()
            .Filter(p => p.Kind)
            .Filter(p => p.Team)
            .Filter(p => p.JoinedOn, "Joined")
            .Tab("Active", _ => p => p.LeftOn == null)
            .Tab("Members", _ => p => p.LeftOn == null && p.Kind == PersonKind.Member, "user-round", Tone.Info)
            .Tab("Staff", _ => p => p.LeftOn == null && p.Kind == PersonKind.Staff, "id-card", Tone.Primary)
            .Tab("Volunteers", _ => p => p.LeftOn == null && p.Kind == PersonKind.Volunteer, "heart-handshake", Tone.Success)
            .Tab("Left", _ => p => p.LeftOn != null, "log-out")
            .Board(p => p.Kind)
            .DefaultSort(p => p.Name));

        r.Form(f => f
            .Section("Person", s => s
                .Field(p => p.Name)
                .Field(p => p.Role).Placeholder("Goalkeeper, trainer")
                .Field(p => p.Email).Unique()
                .Field(p => p.Phone))
            .Section("In the club", s => s
                .Field(p => p.Kind)
                .Field(p => p.Team)
                .Field(p => p.JoinedOn).Label("Joined").Default(_ => DateOnly.FromDateTime(DateTime.UtcNow))
                .Field(p => p.LeftOn).Label("Left"))
            .Section("Only for the office", s => s
                .Field(p => p.MonthlyPay).Money("EUR")
                .Field(p => p.PrivateNotes).LongText()));

        r.View(v => v
            .Section("Person", s => s
                .Entry(p => p.Kind, e => e.Badge())
                .Entry(p => p.Role)
                .Entry(p => p.Team.Name, e => e.Label("Team"))
                .Entry(p => p.Email, e => e.Copyable())
                .Entry(p => p.Phone, e => e.Link())
                .Entry(p => p.JoinedOn, e => e.Label("Joined"))
                .Entry(p => p.LeftOn, e => e.Label("Left")), columns: 3)
            .Section("Only for the office", s => s
                .Entry(p => p.MonthlyPay, e => e.Money("EUR"))
                .Entry(p => p.PrivateNotes, e => e.Wrap()), columns: 3));

        r.Action<MoveInput>("Move to a team", a => a
            .Icon("arrow-right-left")
            .Policy(Rules.Office)
            .Form(f => f.Field(m => m.Team).Select(form => [.. form.Context.Get<ClubDb>().Teams.OrderBy(t => t.Position).AsEnumerable().Select(t => new Choice(t.Id, t.Name))]).FullWidth())
            .Run(async (run, input) =>
            {
                foreach (var person in run.Records)
                {
                    await person.UpdateAsync(x => x.Set(p => p.TeamId, input.Team!.Value));
                }

                return ActionResult.Success(run.Records.Count == 1 ? $"{run.Records[0].Get(p => p.Name)} is in the new team." : $"{run.Records.Count} people are in the new team.");
            }));

        r.Action("Left the club", a => a
            .Icon("log-out")
            .Policy(Rules.Office)
            .When(_ => p => p.LeftOn == null)
            .Confirm("The person moves to the tab \"Left\". An account to sign in stays open until you lock it under Users.")
            .Run(async run =>
            {
                foreach (var person in run.Records)
                {
                    await person.UpdateAsync(x => x.Set(p => p.LeftOn, DateOnly.FromDateTime(DateTime.UtcNow)));
                }
            }));
    }

    /// <summary>The people that somebody may see. The email address connects an account with a person.</summary>
    private static Expression<Func<Person, bool>> Visible(KalvatoContext context)
    {
        if (context.User.IsInRole("Owner") || context.User.IsInRole("Office"))
        {
            return _ => true;
        }

        var email = context.UserName;
        return p => p.Email == email || p.Team.Lead!.Email == email || p.Team.Parent!.Lead!.Email == email;
    }
}
