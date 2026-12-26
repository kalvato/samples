using CustomerRecords.Data;
using Kalvato;
using Kalvato.Resources;

namespace CustomerRecords.Admin;

/// <summary>All contacts at all customers, to find somebody by name.</summary>
public sealed class ContactResource : Resource<Contact>
{
    public override void Configure(ResourceBuilder<Contact> r)
    {
        r.Menu(null, order: 2).Icon("users").EditInPanel();
        r.Table(t => t
            .Column(p => p.Name).Strong().Searchable().Sortable()
            .Column(p => p.Customer.Name).Label("Customer").Searchable().Sortable()
            .Column(p => p.Role)
            .Column(p => p.Email).Searchable().Link(row => "mailto:" + row.Get<string>("Email"), p => p.Email)
            .Column(p => p.Phone)
            .Filter(p => p.Customer)
            .DefaultSort(p => p.Name));
        r.Form(f => f
            .Field(p => p.Name)
            .Field(p => p.Customer)
            .Field(p => p.Role)
            .Field(p => p.Email)
            .Field(p => p.Phone));
    }
}

/// <summary>What was said to whom. The button "Log a conversation" adds to it.</summary>
public sealed class ConversationResource : Resource<Conversation>
{
    public override void Configure(ResourceBuilder<Conversation> r)
    {
        r.Menu(null, order: 3).Icon("messages-square").Title(c => c.Customer.Name).ReadOnly();
        r.Table(t =>
        {
            t.Column(c => c.Customer.Name).Label("Customer").Strong().Searchable();
            Columns(t);
            t.Filter(c => c.Kind).Filter(c => c.Customer).Filter(c => c.At, "Date");
        });
    }

    /// <summary>The page of a customer shows the same columns.</summary>
    public static void Columns(TableBuilder<Conversation> t) => t
        .Column(c => c.At).Label("Date").Sortable()
        .Column(c => c.Kind).Badge()
        .Column(c => c.Summary).Wrap().Searchable()
        .Column(c => c.By)
        .DefaultSort(c => c.At, descending: true);
}

public sealed class TeamMemberResource : Resource<TeamMember>
{
    public override void Configure(ResourceBuilder<TeamMember> r)
    {
        r.Menu("Setup").Icon("contact").EditInPanel();
        r.Table(t => t
            .Column(m => m.Name).Strong().Sortable()
            .Column(m => m.UserId).Label("User")
            .Column(m => m.Customers.Count).Label("Customers")
            .DefaultSort(m => m.Name));
        r.Form(f => f
            .Field(m => m.Name)
            .Field(m => m.UserId).Label("User").Unique().Help("The identifier of this person in your sign-in."));
    }
}
