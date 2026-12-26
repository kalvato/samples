# Customer records

Customers with their contacts, files and conversations, and comments from the whole team. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![The page of a customer, with contacts, a file and comments](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd customer-records
dotnet run
```

**On any computer, with Docker:**

```
cd customer-records
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5105>. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Open a customer, and write a comment at the end of the page.
2. Choose **Continue as Mina Patel** in the menu at the bottom left. Open the same customer, and answer.
3. Go back to Robin. The bell shows that Mina wrote.
4. Open **To contact**, choose a customer, and then **Log a conversation**. It moves the day of the next contact.
5. Select several customers, and give them to a colleague with **Hand over**. The colleague gets a message.
6. Edit a customer, and drop a file under **Files**.
7. Switch the list to the board, and drag a lead to **Active**.

## Where things are

| File | What is in it |
| --- | --- |
| `Admin/CustomerResource.cs` | The list, the form, the page of a customer, and the buttons |
| `Admin/Inputs.cs` | What the buttons ask for |
| `Admin/Others.cs` | Contacts, conversations and the team |
| `Admin/CustomerDashboard.cs` | The first page |
| `Data/Entities.cs` | The classes, and the stages of a customer with their colors |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `SampleUsers.cs` | The three people that you can be in this sample |
| `Program.cs` | The database, the panel and its address |

Uploaded files go to the folder `kalvato-files`. Only people who may see the customer can open them. [Going live](https://kalvato.com/guide/going-live) shows how to keep them somewhere else.

## Before you use it for real

- Delete `SampleUsers.cs`, add [your sign-in](https://kalvato.com/guide/sign-in), and say who may open the panel. Outside the Development environment, the app does not start until you do.
- Give every member of the team the identifier that your sign-in uses. **Mine** and **Hand over** depend on it.
- Delete `SampleData.cs`, the folder `Data/Files` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoCustomerRecords` (`docker compose down -v` with Docker) and run the app again.
