using Kalvato;
using Kalvato.Resources;
using StockRoom.Data;

namespace StockRoom.Admin;

/// <summary>Everything that came in and went out. The panel writes it, so nobody can change it.</summary>
public sealed class MovementResource : Resource<Movement>
{
    public override void Configure(ResourceBuilder<Movement> r)
    {
        r.Menu("Stock", order: 2).Icon("arrow-left-right").Title(m => m.Product.Name).ReadOnly();
        r.Table(t =>
        {
            t.Column(m => m.Product.Name).Label("Product").Strong().Searchable();
            Columns(t);
            t.Filter(m => m.Kind).Filter(m => m.Product).Filter(m => m.At, "Date");
        });
    }

    /// <summary>The page of a product shows the same columns.</summary>
    public static void Columns(TableBuilder<Movement> t) => t
        .Column(m => m.At).Label("Date").Sortable()
        .Column(m => m.Kind).Badge()
        .Column(m => m.Change).Sortable()
        .Column(m => m.Stock).Label("Stock after")
        .Column(m => m.By)
        .Column(m => m.Note)
        .DefaultSort(m => m.At, descending: true);
}

public sealed class CategoryResource : Resource<Category>
{
    public override void Configure(ResourceBuilder<Category> r)
    {
        r.Menu("Setup", order: 1).Icon("folder").EditInPanel();
        r.Table(t => t
            .Column(c => c.Name).Strong().Searchable().Sortable()
            .Column(c => c.Products.Count).Label("Products")
            .DefaultSort(c => c.Name));
        r.Form(f => f.Field(c => c.Name).Unique().FullWidth());
    }
}

public sealed class SupplierResource : Resource<Supplier>
{
    public override void Configure(ResourceBuilder<Supplier> r)
    {
        r.Menu("Setup", order: 2).Icon("factory");
        r.Table(t => t
            .Column(s => s.Name).Strong().Searchable().Sortable()
            .Column(s => s.Email).Searchable().Link(row => "mailto:" + row.Get<string>("Email"), s => s.Email)
            .Column(s => s.Phone)
            .Column(s => s.DeliveryDays).Label("Delivery").Suffix(" days").Sortable()
            .Column(s => s.Products.Count).Label("Products")
            .DefaultSort(s => s.Name));
        r.Form(f => f
            .Field(s => s.Name)
            .Field(s => s.Email)
            .Field(s => s.Phone)
            .Field(s => s.DeliveryDays).Label("Delivery").Suffix("days"));
        r.Relation(s => s.Products, products => products.ReadOnly().Table(t => t
            .Column(p => p.Photo).Label("Picture").Image()
            .Column(p => p.Name).Strong()
            .Column(p => p.Cost).Money("EUR")
            .Column(p => p.Stock)
            .Column(p => p.ReorderAt).Label("Reorder at")));
    }
}
