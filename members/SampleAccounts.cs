using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Identity;

namespace Members;

/// <summary>
/// Three accounts to try the sample with. They only exist in the Development environment.
/// Leave this file out of your own app, and create the first account as in https://kalvato.com/guide/sign-in
/// </summary>
public static class SampleAccounts
{
    private static readonly (string Email, string Role)[] Accounts =
        [("olivia@riverside.example.com", "Owner"), ("marco@riverside.example.com", "Office"), ("hanna@riverside.example.com", "Trainer")];

    public static async Task AddAsync(IServiceProvider services, string password)
    {
        var (users, roles) = (services.GetRequiredService<UserManager<IdentityUser>>(), services.GetRequiredService<RoleManager<IdentityRole>>());
        if (await roles.RoleExistsAsync("Owner"))
        {
            return;
        }

        foreach (var (email, role) in Accounts)
        {
            await roles.CreateAsync(new IdentityRole(role));
            var user = new IdentityUser(email) { Email = email, EmailConfirmed = true };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
            }

            await users.AddToRoleAsync(user, role);
        }
    }
}

/// <summary>Keeps the last messages in memory instead of sending them.</summary>
public sealed class SampleEmails : IEmailSender<IdentityUser>
{
    private readonly ConcurrentQueue<string> _messages = new();

    public Task SendConfirmationLinkAsync(IdentityUser user, string email, string confirmationLink) => Keep(email, "Finish your new account", confirmationLink);

    public Task SendPasswordResetLinkAsync(IdentityUser user, string email, string resetLink) => Keep(email, "Choose a password", resetLink);

    // Kalvato sends links only.
    public Task SendPasswordResetCodeAsync(IdentityUser user, string email, string resetCode) => Task.CompletedTask;

    public string Page() => $"""
        <!doctype html><html lang="en"><meta name="viewport" content="width=device-width"><title>Emails</title>
        <body style="font:16px/1.6 system-ui,sans-serif;max-width:640px;margin:48px auto;padding:0 20px;color-scheme:light dark">
        <h1>Emails of this sample</h1><p>Nothing is really sent. {(_messages.IsEmpty ? "Invite somebody, and the message shows up here." : "")}</p><ul>{string.Concat(_messages.Reverse())}</ul>
        <p><a href="/admin">Back to the panel</a></p></body></html>
        """;

    private Task Keep(string email, string text, string link)
    {
        _messages.Enqueue($"<li>To {WebUtility.HtmlEncode(email)}: <a href=\"{WebUtility.HtmlEncode(link)}\">{text}</a></li>");
        while (_messages.Count > 50)
        {
            _messages.TryDequeue(out _);
        }

        return Task.CompletedTask;
    }
}
