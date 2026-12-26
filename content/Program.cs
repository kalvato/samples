using System.Security.Claims;
using Kalvato;
using Kalvato.Files;
using Magazine.Admin;
using Magazine.Data;
using Magazine.Site;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<MagazineDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "The Kitchen Garden";
    panel.AddEntityFramework<MagazineDb>();
    panel.AddResourcesFromAssemblyContaining<ArticleResource>();
    panel.AddSettings<SiteSettings>("Site settings", s => s
        .Menu("Setup")
        .Form(f => f
            .Field(x => x.Name)
            .Field(x => x.Tagline)
            .Field(x => x.Footer).LongText()));
    panel.Menu(menu => menu.Link("Open the site", "/", link => (link.Icon, link.Group, link.NewTab) = ("globe", "Setup", true)));
});

builder.Services.AddScoped<Html>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<MagazineDb>(), app.Services.GetRequiredService<IFileStore>());
}

if (app.Environment.IsDevelopment())
{
    // Everybody is the same person here, so that the sample opens without a password.
    // Your own app has a sign-in instead: https://kalvato.com/guide/sign-in
    var user = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "clara"), new(ClaimTypes.Name, "Clara Nunes")], "sample"));
    app.Use((http, next) =>
    {
        http.User = user;
        return next();
    });
}

// Outside the Development environment, the app only starts once this line says who may come in,
// for example with .RequireAuthorization("Editors").
app.MapKalvato("/admin");

// The site itself. Everybody can read it.
SitePages.Map(app);

app.Run();
