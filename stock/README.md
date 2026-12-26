# Stock and products

Products with pictures, prices and amounts that you change right in the list, and a record of everything that came in and went out. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![A list of products with a picture, and fields for the price and the amount](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd stock
dotnet run
```

**On any computer, with Docker:**

```
cd stock
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5104>. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Open **Products**, and type a new amount in the column **Stock**. Then open the product: the change stands under **Movements**, with your name.
2. Type a price that is lower than what the product costs. It is not saved, and a message says why.
3. Open a product, and choose **Receive** or **Take out**. You cannot take out more than there is.
4. Select several products, and change all their prices by a percentage with **Change prices**.
5. Choose **Order list** to save a list of what runs low, for each supplier.
6. Switch to the cards above the list to see the pictures.

## Where things are

| File | What is in it |
| --- | --- |
| `Admin/ProductResource.cs` | The list, the form, the buttons, and the rule that writes down every new amount |
| `Admin/Inputs.cs` | What the buttons ask for |
| `Admin/Others.cs` | Movements, categories and suppliers |
| `Admin/StockDashboard.cs` | The first page |
| `Data/Entities.cs` | The classes, and the kinds of movements with their colors |
| `Data/StockReason.cs` | Tells the list of movements why an amount changed |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so it never looks old. Records that you add stay where they are |
| `Program.cs` | The database, the panel and its address |

Uploaded pictures go to the folder `kalvato-files`. [Going live](https://kalvato.com/guide/going-live) shows how to keep them somewhere else.

## Before you use it for real

- Remove the sample user in `Program.cs`, add [your sign-in](https://kalvato.com/guide/sign-in), and say who may open the panel. Outside the Development environment, the app does not start until you do.
- Delete `SampleData.cs`, the folder `Data/Pictures` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoStockRoom` (`docker compose down -v` with Docker) and run the app again.
