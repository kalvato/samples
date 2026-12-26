# Kalvato samples

Small, complete apps built with [Kalvato](https://kalvato.com), an open-source admin panel in plain C#. Each folder stands on its own: copy it, run it, and make it yours.

| Sample | What it shows |
| --- | --- |
| [Order desk](order-desk) | Totals, payments and shipping, with a button for each step |
| [Bookings](bookings) | Appointments on a calendar. Drag one to move it |
| [Help desk](help-desk) | Requests on a board, from new to solved |
| [Stock and products](stock) | Pictures, prices and amounts, changed right in the list |
| [Customer records](customer-records) | Contacts, files and conversations, with comments from the whole team |
| [Content](content) | Articles with rich text, pictures and tags, pages made of blocks, and the site that shows them |
| [Members and staff](members) | Teams, people and accounts. Each role sees only what it may see |
| [Customer portal](customer-portal) | Two panels in one app. Customers see only their own projects, requests and invoices |

## Run one

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and SQL Server LocalDB or Docker.

The samples are set up for SQL Server and PostgreSQL. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

```
cd order-desk
dotnet run
```

The README in each folder has the address, the steps for Docker, and things to try.

## License

[MIT](LICENSE). Use the code in your own apps, also in commercial ones.
