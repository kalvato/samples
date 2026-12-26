# Customer portal

One app with two panels. The studio works on projects, requests and invoices for all customers, and every customer signs in to a portal that only shows their own. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![The portal of a customer, with projects, open invoices and requests](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd customer-portal
dotnet run
```

**On any computer, with Docker:**

```
cd customer-portal
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5108>, and choose who you want to be. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Continue as **Aoife Kelly**. She owns Harbour Books, and sees nothing of the other customers.
2. Open **Requests** and send one, with a file if you like. The list of projects in the form only has hers.
3. Choose **Continue as somebody else** in the menu at the bottom left, and take **Nora Lind** from the studio. The new request is there. Answer it.
4. Compare a project. Nora sees the budget and the notes, and Aoife does not.
5. Go back to Aoife. The bell brings her to the answer.
6. Continue as **Reto Keller**. He belongs to two companies, and switches between them at the top left.

## Where things are

| File | What is in it |
| --- | --- |
| `Program.cs` | The two panels, their addresses, and who may open which one |
| `Portal/PortalPanel.cs` | Everything that customers see, and the line that keeps them apart |
| `Admin/Resources.cs` | What the studio sees |
| `Admin/StudioDashboard.cs` | The first page of the studio |
| `Data/Entities.cs` | The classes |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `SampleUsers.cs` | The three people that you can be in this sample |

Uploaded files go to the folder `kalvato-files`. Only people who may see the record can open them. [Going live](https://kalvato.com/guide/going-live) shows how to keep them somewhere else.

## Before you use it for real

- Delete `SampleUsers.cs`, and add [your sign-in](https://kalvato.com/guide/sign-in). Give the studio the role `Team` and customers the role `Customer`.
- Add the people of each customer under **Customers**, with the identifier that your sign-in uses. That is how the portal knows where somebody belongs.
- Delete `SampleData.cs`, the folder `Data/Files` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

More about this: [Several companies, one database](https://kalvato.com/guide/tenants).

To start over with fresh data, delete the database `KalvatoCustomerPortal` (`docker compose down -v` with Docker) and run the app again.
