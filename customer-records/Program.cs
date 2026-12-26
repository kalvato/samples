using CustomerRecords;
using CustomerRecords.Admin;
using CustomerRecords.Data;
using Kalvato;
using Kalvato.Files;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<CustomerDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "Customer records";
    panel.AddEntityFramework<CustomerDb>();
    panel.AddResourcesFromAssemblyContaining<CustomerResource>();
    if (builder.Environment.IsDevelopment())
    {
        panel.Menu(SampleUsers.AddLinks);
    }
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<CustomerDb>(), app.Services.GetRequiredService<IFileStore>());
}

if (app.Environment.IsDevelopment())
{
    // Opens the sample without a password, as somebody of the team.
    // Your own app has a sign-in instead: https://kalvato.com/guide/sign-in
    SampleUsers.Use(app);
}

app.MapGet("/", () => Results.Redirect("/admin"));

// Outside the Development environment, the app only starts once this line says who may come in,
// for example with .RequireAuthorization("Team").
app.MapKalvato("/admin");

app.Run();
