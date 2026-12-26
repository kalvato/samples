using CustomerPortal;
using CustomerPortal.Admin;
using CustomerPortal.Data;
using CustomerPortal.Portal;
using Kalvato;
using Kalvato.Files;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<StudioDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

// Your own app has a real sign-in here: https://kalvato.com/guide/sign-in
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => (options.LoginPath, options.AccessDeniedPath, options.Cookie.Name) = ("/", "/", "customer-portal"));
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Team", policy => policy.RequireRole("Team"))
    .AddPolicy("Customers", policy => policy.RequireRole("Customer"));

// The first panel is for the studio. It shows the work for all customers.
builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "Studio North";
    panel.AddEntityFramework<StudioDb>();
    panel.AddResource<ProjectResource>().AddResource<RequestResource>().AddResource<InvoiceResource>().AddResource<CustomerResource>();
    panel.AddDashboard<StudioDashboard>();
    if (builder.Environment.IsDevelopment())
    {
        panel.Menu(SampleUsers.AddLink);
    }
});

// The second panel is for the customers. Each of them only sees their own company.
builder.Services.AddKalvatoPanel("portal", panel =>
{
    panel.AddEntityFramework<StudioDb>();
    PortalPanel.Configure(panel);
    if (builder.Environment.IsDevelopment())
    {
        panel.Menu(SampleUsers.AddLink);
    }
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<StudioDb>(), app.Services.GetRequiredService<IFileStore>());
}

if (app.Environment.IsDevelopment())
{
    // The first page asks who you want to be, without any password.
    SampleUsers.Map(app);
}

app.MapKalvato("/admin").RequireAuthorization("Team");
app.MapKalvato("/portal", "portal").RequireAuthorization("Customers");

app.Run();
