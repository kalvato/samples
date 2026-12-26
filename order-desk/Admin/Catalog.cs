using Kalvato;
using Kalvato.Resources;
using OrderDesk.Data;

namespace OrderDesk.Admin;

public sealed class CustomerResource : Resource<Customer>
{
    public override void Configure(ResourceBuilder<Customer> r)
    {
        r.Menu("Sales", order: 2).Icon("users");

        r.Table(t => t
            .Column(c => c.Name).Strong().Searchable().Sortable()
            .Column(c => c.Email).Searchable().Link(row => "mailto:" + row.Get<string>("Email"), c => c.Email)
            .Column(c => c.City).Sortable()
            .Column(c => c.Orders.Count).Label("Orders")
            .Filter(c => c.City)
            .DefaultSort(c => c.Name));

        r.Form(f => f
            .Field(c => c.Name)
            .Field(c => c.Email).Unique()
            .Field(c => c.Phone)
            .Field(c => c.Address)
            .Field(c => c.City));

        r.Relation(c => c.Orders, orders => orders.ReadOnly().Table(t => t
            .Column(o => o.Number).Strong()
            .Column(o => o.Status).Badge()
            .Column(o => o.PlacedAt).Label("Placed")
            .Column(o => o.Total).Money("EUR").Total()
            .DefaultSort(o => o.PlacedAt, descending: true)));
    }
}

public sealed class ProductResource : Resource<Product>
{
    public override void Configure(ResourceBuilder<Product> r)
    {
        r.Menu("Catalog").Icon("package").EditInPanel();

        r.Table(t => t
            .Column(p => p.Name).Strong().Searchable().Sortable()
            .Column(p => p.Sku).Label("SKU").Searchable()
            .Column(p => p.Price).Money("EUR").Sortable().Editable()
            .Column(p => p.IsForSale).Label("For sale").Editable()
            .Filter(p => p.IsForSale, "For sale")
            .DefaultSort(p => p.Name));

        r.Form(f => f
            .Field(p => p.Name).FullWidth()
            .Field(p => p.Sku).Label("SKU").Unique()
            .Field(p => p.Price).Money("EUR")
            .Field(p => p.IsForSale).Label("For sale").Toggle());
    }
}
