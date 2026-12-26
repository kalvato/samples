using System.Security.Claims;
using Kalvato;
using Microsoft.EntityFrameworkCore;
using OrderDesk.Admin;
using OrderDesk.Data;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<OrderDeskDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "Order desk";
    panel.AddEntityFramework<OrderDeskDb>();
    panel.AddResourcesFromAssemblyContaining<OrderResource>();
    panel.Menu(menu => menu.Group("Sales").Group("Catalog"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<OrderDeskDb>());
}

if (app.Environment.IsDevelopment())
{
    // Everybody is the same person here, so that the sample opens without a password.
    // Your own app has a sign-in instead: https://kalvato.com/guide/sign-in
    var user = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "robin"), new(ClaimTypes.Name, "Robin Clarke")], "sample"));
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
