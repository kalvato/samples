using System.Security.Claims;
using Bookings.Admin;
using Bookings.Data;
using Kalvato;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<BookingsDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "Maple Street Hair";
    panel.AddEntityFramework<BookingsDb>();
    panel.AddResourcesFromAssemblyContaining<AppointmentResource>();
    panel.Menu(menu => menu.Group("Salon"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<BookingsDb>());
}

if (app.Environment.IsDevelopment())
{
    // Everybody is the same person here, so that the sample opens without a password.
    // Your own app has a sign-in instead: https://kalvato.com/guide/sign-in
    var user = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "nora"), new(ClaimTypes.Name, "Nora Feld")], "sample"));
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
