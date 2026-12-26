using System.Security.Claims;
using Kalvato;
using Kalvato.Files;
using Microsoft.EntityFrameworkCore;
using StockRoom.Admin;
using StockRoom.Data;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<StockDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

// Carries the reason of a change to the list of movements.
builder.Services.AddScoped<StockReason>();

builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "Stock room";
    panel.AddEntityFramework<StockDb>();
    panel.AddResourcesFromAssemblyContaining<ProductResource>();
    panel.Menu(menu => menu.Group("Stock").Group("Setup"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<StockDb>(), app.Services.GetRequiredService<IFileStore>());
}

if (app.Environment.IsDevelopment())
{
    // Everybody is the same person here, so that the sample opens without a password.
    // Your own app has a sign-in instead: https://kalvato.com/guide/sign-in
    var user = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "sam"), new(ClaimTypes.Name, "Sam Porter")], "sample"));
    app.Use((http, next) =>
    {
        http.User = user;
        return next();
    });
}

app.MapGet("/", () => Results.Redirect("/admin"));

// Outside the Development environment, the app only starts once this line says who may come in,
// for example with .RequireAuthorization("Admins").
app.MapKalvato("/admin");

app.Run();
