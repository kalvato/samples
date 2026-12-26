using System.Security.Claims;
using Kalvato;

namespace CustomerRecords;

/// <summary>
/// Three people to try the sample with. The menu at the bottom left switches between them, without any password.
/// Leave this file out of your own app.
/// </summary>
public static class SampleUsers
{
    private const string Cookie = "customer-records-user";

    private static readonly (string Id, string Name)[] People = [("robin", "Robin Clarke"), ("mina", "Mina Patel"), ("felix", "Felix Braun")];

    public static void AddLinks(MenuBuilder menu)
    {
        foreach (var (id, name) in People)
        {
            menu.UserLink($"Continue as {name}", $"/as/{id}", link => link.Icon = "user-round");
        }
    }

    public static void Use(WebApplication app)
    {
        app.Use((http, next) =>
        {
            var chosen = http.Request.Cookies[Cookie];
            var (id, name) = People.FirstOrDefault(person => person.Id == chosen, People[0]);
            http.User = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id), new(ClaimTypes.Name, name)], "sample"));
            return next();
        });
        app.MapGet("/as/{id}", (string id, HttpContext http) =>
        {
            http.Response.Cookies.Append(Cookie, id, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax });
            return Results.Redirect("/admin");
        });
    }
}
