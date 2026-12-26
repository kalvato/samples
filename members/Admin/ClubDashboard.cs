using Kalvato.Dashboards;
using Members.Data;

namespace Members.Admin;

/// <summary>Everybody gets the same page, with the numbers of the people that they may see.</summary>
public sealed class ClubDashboard : Dashboard
{
    public override void Configure(DashboardBuilder d) => d
        .Title("Overview")
        .Number<Person>("Members", w => w.Where(p => p.LeftOn == null && p.Kind == PersonKind.Member).Icon("user-round").Link("Open the list", "people?tab=members"))
        .Number<Person>("Staff", w => w.Where(p => p.LeftOn == null && p.Kind == PersonKind.Staff).Icon("id-card").Link("Open the list", "people?tab=staff"))
        .Number<Person>("Volunteers", w => w.Where(p => p.LeftOn == null && p.Kind == PersonKind.Volunteer).Icon("heart-handshake").Link("Open the list", "people?tab=volunteers"))
        .Number<Person>("Left", w => w.Where(p => p.LeftOn != null).Icon("log-out").Link("Open the list", "people?tab=left"))
        .Table<Person>("Joined last", t => t
            .Column(p => p.Name).Column(p => p.Team.Name).Label("Team").Column(p => p.JoinedOn).Label("Joined")
            .DefaultSort(p => p.JoinedOn, descending: true), w => w.Where(p => p.LeftOn == null).Rows(6))
        .Chart<Person>("People by team", w => w.Where(p => p.LeftOn == null).By(p => p.Team.Name).Bar());
}
