# Help desk

Requests of customers on a board, from new to solved. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![Tickets on a board with a column for each status](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd help-desk
dotnet run
```

**On any computer, with Docker:**

```
cd help-desk
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5103>. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Open **Tickets**, and drag a card to another column.
2. Open a new ticket, and choose **Assign to me**. It moves to **In progress**, and shows up in the tab **Mine**.
3. Choose **Reply**, write an answer, and either wait for the customer or solve the ticket.
4. Write a comment below a ticket. That is a note for the team.
5. Change the priority of a ticket. The time when it is due follows.

## Where things are

| File | What is in it |
| --- | --- |
| `Admin/TicketResource.cs` | The board, the form, the page of a ticket and the buttons |
| `Admin/People.cs` | Customers and the team |
| `Admin/SupportDashboard.cs` | The first page |
| `Data/Entities.cs` | The classes, and the columns of the board |
| `Data/ResponseTimes.cs` | How long the team has for each priority |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `Program.cs` | The database, the panel and its address |

The button **Reply** saves the answer. It does not send an email, so add your own mail service in that place.

## Before you use it for real

- Remove the sample user in `Program.cs`, add [your sign-in](https://kalvato.com/guide/sign-in), and say who may open the panel. Outside the Development environment, the app does not start until you do.
- Delete `SampleData.cs` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoHelpDesk` (`docker compose down -v` with Docker) and run the app again.
