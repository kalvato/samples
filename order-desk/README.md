# Order desk

Orders with totals, payments and shipping, and a button for each step. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![A list of orders with a tab for each step](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd order-desk
dotnet run
```

**On any computer, with Docker:**

```
cd order-desk
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5101>. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Open **Orders**, then an order under **To pay**. Choose **Record payment**, and leave the amount empty to pay all that is open. A smaller amount is saved as a part payment.
2. Go on with **Mark as packed**, **Ship** and **Mark as delivered**. Each button only shows when the order is ready for it.
3. Select several orders under **To pack**, and pack them all at once.
4. Create an order. The price comes from the product, and the total follows the items.
5. Cancel a paid order from the menu with the three dots. The refund shows up under **Payments**.

## Where things are

| File | What is in it |
| --- | --- |
| `Admin/OrderResource.cs` | The list, the form, the page of an order, and the buttons for each step |
| `Admin/Inputs.cs` | What the buttons ask for |
| `Admin/Catalog.cs` | Customers and products |
| `Admin/SalesDashboard.cs` | The first page |
| `Data/Entities.cs` | The classes, and the steps of an order with their colors |
| `Data/Totals.cs` | Adds up an order after every change |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `Program.cs` | The database, the panel and its address |

## Before you use it for real

- Remove the sample user in `Program.cs`, add [your sign-in](https://kalvato.com/guide/sign-in), and say who may open the panel. Outside the Development environment, the app does not start until you do.
- Delete `SampleData.cs` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoOrderDesk` (`docker compose down -v` with Docker) and run the app again.
