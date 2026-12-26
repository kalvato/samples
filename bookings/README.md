# Bookings

Appointments of a hair salon on a calendar. Drag one to move it to another day. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![Appointments on the days of a month](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd bookings
dotnet run
```

**On any computer, with Docker:**

```
cd bookings
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5102>. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Open **Appointments**, and drag one to another day.
2. Drag one to a Sunday, or to a day when the stylist is busy at that time. It goes back, and a message says why.
3. Create an appointment. The end and the price come from the service.
4. Open an appointment that is yellow, and choose **Confirm**.
5. Filter by a stylist to see one calendar at a time.

## Where things are

| File | What is in it |
| --- | --- |
| `Admin/AppointmentResource.cs` | The calendar, the form, the rules and the buttons |
| `Admin/Salon.cs` | Clients, services and stylists |
| `Admin/SalonDashboard.cs` | The first page |
| `Data/Entities.cs` | The classes, and the states of an appointment with their colors |
| `Data/OpeningHours.cs` | When the salon is open |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `Program.cs` | The database, the panel and its address |

## Before you use it for real

- Remove the sample user in `Program.cs`, add [your sign-in](https://kalvato.com/guide/sign-in), and say who may open the panel. Outside the Development environment, the app does not start until you do.
- Delete `SampleData.cs` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoBookings` (`docker compose down -v` with Docker) and run the app again.
