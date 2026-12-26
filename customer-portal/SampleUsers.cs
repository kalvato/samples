using System.Net;
using System.Security.Claims;
using Kalvato;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CustomerPortal;

/// <summary>
/// Three people to try the sample with. The first page signs you in as one of them, without any password.
/// Leave this file out of your own app.
/// </summary>
public static class SampleUsers
{
    private static readonly (string Id, string Name, string Role, string About)[] People =
    [
        ("nora", "Nora Lind", "Team", "works at the studio, and sees the projects of all customers"),
        ("aoife", "Aoife Kelly", "Customer", "owns Harbour Books, and sees the portal of her shop"),
        ("reto", "Reto Keller", "Customer", "works for Alpine Cheese and for Lake Hotel, and switches between the two"),
    ];

    public static void AddLink(MenuBuilder menu) => menu.UserLink("Continue as somebody else", "/", link => link.Icon = "users-round");

    public static void Map(WebApplication app)
    {
        app.MapGet("/", () => Results.Content(Page(), "text/html; charset=utf-8"));
        app.MapGet("/as/{id}", async (string id, HttpContext http) =>
        {
            var person = Array.Find(People, person => person.Id == id);
            if (person.Id is null)
            {
                return Results.NotFound();
            }

            var identity = new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, person.Id), new(ClaimTypes.Name, person.Name), new(ClaimTypes.Role, person.Role)],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(new ClaimsPrincipal(identity));
            return Results.Redirect(person.Role == "Team" ? "/admin" : "/portal");
        });
    }

    private static string Page() => $$"""
        <!doctype html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>Studio North</title>
        <style>
        :root{color-scheme:light dark}
        body{font:17px/1.6 system-ui,sans-serif;max-width:560px;margin:14vh auto;padding:0 24px}
        h1{font-size:30px;line-height:1.2;margin:0 0 8px}ul{list-style:none;padding:0;margin:28px 0}
        a{display:block;color:inherit;text-decoration:none;border:1px solid #8886;border-radius:10px;padding:14px 18px;margin:12px 0}
        a:hover,a:focus-visible{border-color:#0f766e;outline:1px solid #0f766e}b{display:block}span,p{opacity:.75}
        </style>
        </head>
        <body>
        <h1>Who do you want to be?</h1>
        <p>This page stands in for a sign-in. It is only there while you develop.</p>
        <ul>{{string.Concat(People.Select(person => $"<li><a href=\"/as/{person.Id}\"><b>{WebUtility.HtmlEncode(person.Name)}</b><span>{WebUtility.HtmlEncode(person.About)}</span></a></li>"))}}</ul>
        </body>
        </html>
        """;
}
