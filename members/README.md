# Members and staff

A sports club with its teams, members and staff. Everybody signs in, and sees only what their role allows. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![The list of people as the owner sees it, with teams and pay](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd members
dotnet run
```

**On any computer, with Docker:**

```
cd members
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5107>, and sign in with one of these accounts. The password of all three is `Only-for-this-sample-1`.

| Account | Role | What this person sees |
| --- | --- | --- |
| `olivia@riverside.example.com` | Owner | Everybody, and the accounts and roles |
| `marco@riverside.example.com` | Office | Everybody, with pay and private notes |
| `hanna@riverside.example.com` | Trainer | The people in the football teams, without pay and notes |

The first start creates the database and fills it with sample data. This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Sign in as Olivia, and look at **People** and **Teams**. Drag a team below another one.
2. Open **Users**, and act as Hanna from the menu of the row. The list gets shorter, and the pay is gone.
3. As Hanna, edit somebody. She can correct a phone number, but not move people to another team.
4. Stop acting, select a few people, and choose **Move to a team**.
5. Under **Users**, invite `tomas@riverside.example.com` as a trainer. The message with the link is at <http://localhost:5107/emails>. Tomas leads the swimmers, so he sees them once he signs in.

## Where things are

| File | What is in it |
| --- | --- |
| `Program.cs` | The sign-in, and which roles stand behind each rule |
| `Admin/Rules.cs` | The names of the rules |
| `Admin/PersonResource.cs` | The people: who sees whom, who sees what, and who may change it |
| `Admin/TeamResource.cs` | The tree of teams. Everybody sees it, with the name of each lead and the number of people |
| `Admin/ClubDashboard.cs` | The first page. It only counts the people that somebody may see |
| `Data/Entities.cs` | The classes |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `SampleAccounts.cs` | The three accounts, and the page that shows emails instead of sending them |

An account and a person belong together when they have the same email address.

## Before you use it for real

- Delete `SampleAccounts.cs`, and create [your first account](https://kalvato.com/guide/sign-in) with a password from your own configuration.
- Register a class that sends emails through your mail service, and set `SiteUrl`, so that invitations arrive.
- Think about `RequireTwoFactor`, which asks everybody for a code from an app too.
- Delete `SampleData.cs` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoMembers` (`docker compose down -v` with Docker) and run the app again.
