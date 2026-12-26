using Kalvato;
using Members;
using Members.Admin;
using Members.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json says which database to use: SqlServer or PostgreSQL.
var database = builder.Configuration["Database"];
var connection = builder.Configuration.GetConnectionString(database!);
builder.Services.AddDbContext<ClubDb>(options => _ = database == "PostgreSQL"
    ? options.UseNpgsql(connection)
    : options.UseSqlServer(connection));

// The accounts and roles of ASP.NET Core Identity, in the same database as the members.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<ClubDb>()
    .AddDefaultTokenProviders();
builder.Services.AddKalvatoIdentity<IdentityUser>(options =>
{
    options.AllowPasswordReset = true;
    options.AllowActingAs = true;
});

// Who may do what. The resources in the folder Admin use these names.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Rules.Staff, policy => policy.RequireRole("Owner", "Office", "Trainer"))
    .AddPolicy(Rules.Office, policy => policy.RequireRole("Owner", "Office"))
    .AddPolicy(Rules.Accounts, policy => policy.RequireRole("Owner"));

builder.Services.AddKalvato(panel =>
{
    panel.BrandName = "Riverside Club";
    panel.AddEntityFramework<ClubDb>().AddUsers<IdentityUser, IdentityRole>(Rules.Accounts, users => users.Group = "Accounts");
    panel.AddResourcesFromAssemblyContaining<PersonResource>();
    if (builder.Environment.IsDevelopment())
    {
        panel.Menu(menu => menu.UserLink("Emails of this sample", "/emails", link => link.Icon = "mail"));
    }
});

// Shows emails at /emails instead of sending them. Use your own mail service here.
builder.Services.AddSingleton<SampleEmails>();
builder.Services.AddSingleton<IEmailSender<IdentityUser>>(services => services.GetRequiredService<SampleEmails>());

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SampleData.PrepareAsync(scope.ServiceProvider.GetRequiredService<ClubDb>());
    if (app.Environment.IsDevelopment())
    {
        await SampleAccounts.AddAsync(scope.ServiceProvider, app.Configuration["SamplePassword"]!);
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapGet("/emails", (SampleEmails emails) => Results.Content(emails.Page(), "text/html; charset=utf-8"));
}

app.MapGet("/", () => Results.Redirect("/admin"));
app.MapKalvatoIdentity();
app.MapKalvato("/admin").RequireAuthorization(Rules.Staff);

app.Run();
