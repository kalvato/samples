using System.Globalization;
using CustomerRecords.Data;
using Kalvato;
using Kalvato.Actions;
using Kalvato.Resources;
using Microsoft.EntityFrameworkCore;

namespace CustomerRecords.Admin;

public sealed class CustomerResource : Resource<Customer>
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public override void Configure(ResourceBuilder<Customer> r)
    {
        r.Menu(null, order: 1).Icon("building-2");

        // Everybody can write below a customer. Whoever wrote there before gets a message.
        r.Comments();

        r.Table(t => t
            .Column(c => c.Name).Strong().Searchable().Sortable().Description(c => c.Industry)
            .Column(c => c.Stage).Badge().Sortable()
            .Column(c => c.City).Searchable().Sortable().Description(c => c.Country)
            .Column(c => c.Owner!.Name).Label("Looked after by").Sortable()
            .Column(c => c.Contacts.Count).Label("Contacts")
            .Column(c => c.LastContactAt).Label("Last contact").Ago().Sortable()
            .Column(c => c.NextContactOn).Label("Next contact").Sortable()
            .Column(c => c.Tags).Tags().Hidden()
            .Column(c => c.AddedAt).Label("Added").Date().Sortable().Hidden()
            .Filter(c => c.Stage)
            .Filter(c => c.Owner, "Looked after by")
            .Filter(c => c.Industry)
            .Filter(c => c.Country)
            .Tab("All")
            .Tab("Mine", ctx => c => c.Owner!.UserId == ctx.UserId, "user-check", Tone.Primary)
            .Tab("To contact", _ =>
            {
                var today = Today;
                return c => c.NextContactOn <= today;
            }, "phone", Tone.Warning)
            .Tab("Leads", _ => c => c.Stage == Stage.Lead, "sprout", Tone.Info)
            .Board(c => c.Stage)
            .DefaultSort(c => c.Name));

        r.Form(f => f.Tabs(tabs => tabs
            .Add("Customer", t => t
                .Field(c => c.Name).Unique()
                .Field(c => c.Industry).Suggestions("Bakery", "Bookshop", "Fashion", "Florist", "Food", "Homeware", "Stationery", "Toys")
                .Field(c => c.Stage).Buttons().FullWidth()
                .Field(c => c.Owner).Label("Looked after by").Default(ctx => ctx.Get<CustomerDb>().TeamMembers.Where(m => m.UserId == ctx.UserId).Select(m => (int?)m.Id).FirstOrDefault())
                .Field(c => c.NextContactOn).Label("Next contact")
                .Field(c => c.Tags).Tags().FullWidth(), icon: "building-2")
            .Add("Address", t => t
                .Field(c => c.Address).FullWidth()
                .Field(c => c.City)
                .Field(c => c.Country)
                .Field(c => c.Phone)
                .Field(c => c.Website), icon: "map-pin")
            .Add("Contacts", t => t
                .Repeater(c => c.Contacts, person => person
                    .Field(p => p.Name)
                    .Field(p => p.Role)
                    .Field(p => p.Email)
                    .Field(p => p.Phone)), icon: "users")
            .Add("Files", t => t
                .Field(c => c.Files).Files(10, "customers", ".pdf", ".docx", ".xlsx", ".png", ".jpg").Items(max: 20).Help("Agreements, price lists, reports."), icon: "paperclip")));

        r.View(v => v
            .Section("Customer", s => s
                .Entry(c => c.Stage, e => e.Badge())
                .Entry(c => c.Industry)
                .Entry(c => c.Owner!.Name, e => e.Label("Looked after by"))
                .Entry(c => c.LastContactAt, e => e.Label("Last contact"))
                .Entry(c => c.NextContactOn, e => e.Label("Next contact"))
                .Entry(c => c.Tags, e => e.Tags()), columns: 3)
            .Section("Address", s => s
                .Entry(c => c.Address)
                .Entry(c => c.City)
                .Entry(c => c.Country)
                .Entry(c => c.Phone, e => e.Link())
                .Entry(c => c.Website, e => e.Link()), columns: 3)
            .Section("Files", s => s.Entry(c => c.Files, e => e.Files()), columns: 1));

        r.Relation(c => c.Contacts, contacts => contacts.Table(t => t
            .Column(p => p.Name).Strong()
            .Column(p => p.Role)
            .Column(p => p.Email).Copyable()
            .Column(p => p.Phone)));
        r.Relation(c => c.Conversations, talks => talks.ReadOnly().Table(ConversationResource.Columns));

        r.BeforeSave(change =>
        {
            if (change.IsNew)
            {
                change.Set(c => c.AddedAt, DateTimeOffset.UtcNow);
            }

            return Task.CompletedTask;
        });

        AddButtons(r);
    }

    private static void AddButtons(ResourceBuilder<Customer> r)
    {
        r.Action<ConversationInput>("Log a conversation", a => a
            .Icon("message-circle-plus")
            .On(ActionPlace.Row | ActionPlace.Page)
            .Form(f => f
                .Field(c => c.Kind).Buttons().FullWidth()
                .Field(c => c.Summary).LongText().Placeholder("What was said, and what comes next")
                .Field(c => c.NextContactOn).Label("Next contact").Help("Leave it empty when there is nothing planned."))
            .Run(async (run, input) =>
            {
                var customer = run.Records[0];
                var db = run.Get<CustomerDb>();
                db.Add(new Conversation
                {
                    CustomerId = int.Parse(customer.Key, CultureInfo.InvariantCulture),
                    Kind = input.Kind,
                    Summary = input.Summary,
                    At = DateTimeOffset.UtcNow,
                    By = run.Context.UserName ?? "",
                });
                await db.SaveChangesAsync();
                await customer.UpdateAsync(c =>
                {
                    c.Set(x => x.LastContactAt, DateTimeOffset.UtcNow);
                    c.Set(x => x.NextContactOn, input.NextContactOn);
                });
                return ActionResult.Success("The conversation is saved.");
            }));

        r.Action<HandOverInput>("Hand over", a => a
            .Icon("user-round-pen")
            .Form(f => f
                .Field(h => h.Colleague).Select(form => [.. form.Context.Get<CustomerDb>().TeamMembers.OrderBy(m => m.Name).AsEnumerable().Select(m => new Choice(m.UserId, m.Name))]).FullWidth()
                .Field(h => h.Message).LongText())
            .Run(async (run, input) =>
            {
                var colleague = await run.Get<CustomerDb>().TeamMembers.SingleAsync(m => m.UserId == input.Colleague);
                foreach (var customer in run.Records)
                {
                    await customer.UpdateAsync(c => c.Set(x => x.OwnerId, colleague.Id));
                }

                // The colleague finds this behind the bell.
                var names = string.Join(", ", run.Records.Take(3).Select(c => c.Get(x => x.Name))) + (run.Records.Count > 3 ? " and more" : "");
                await run.Get<IKalvatoNotifier>().SendAsync(colleague.UserId, new(
                    $"{run.Context.UserName} handed over {names}", input.Message, Link: run.Records.Count == 1 ? $"customers/{run.Records[0].Key}" : "customers?tab=mine", Icon: "user-round-pen"));
                return ActionResult.Success($"{colleague.Name} looks after {names} now.");
            }));
    }
}
