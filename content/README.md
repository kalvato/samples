# Content

A small magazine: articles with formatted text, pictures and tags, pages that are put together from blocks, and the site that readers see. Built with [Kalvato](https://kalvato.com), an admin panel in plain C#.

![The list of articles, with their covers, tags and the day they go online](screenshot.png)

## Run it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, and a database.

**On Windows, with SQL Server LocalDB** (it comes with Visual Studio):

```
cd content
dotnet run
```

**On any computer, with Docker:**

```
cd content
docker compose up -d --wait
dotnet run --launch-profile postgres
```

Then open <http://localhost:5106/admin> for the panel, and <http://localhost:5106> for the site. The first start creates the database and fills it with sample data.

This sample is set up for SQL Server and PostgreSQL. To use a server of your own, change the connection in `appsettings.json`. Kalvato itself works with [more databases](https://github.com/kalvato/kalvato/blob/main/docs/guide.md#databases), such as MySQL, MariaDB, Oracle, SQLite and MongoDB.

## Try this

1. Choose **New article**, and type a title. The address follows the title. Write some text and save.
2. Open the article and choose **Publish**. It is now the first one on the site.
3. Publish another one with a day in the future. It waits under **Planned**, and in the calendar.
4. Open **Show on the site** for an article that is not online yet. Only editors see this preview.
5. Under **Pages**, open **About us**. Move the blocks, add a quote or a picture, and look at the page on the site.
6. Drag the pages into another order. The menu of the site follows.
7. Change the name of the site under **Site settings**.

## Where things are

| File | What is in it |
| --- | --- |
| `Admin/ArticleResource.cs` | The list, the form, and the way from a draft to the site |
| `Admin/Others.cs` | Pages, tags and authors |
| `Admin/Blocks.cs` | The parts that a page can have |
| `Admin/EditorDashboard.cs` | The first page of the panel |
| `Site/SitePages.cs` | The addresses of the site, and the rule for what readers can see |
| `Site/Html.cs` | How the articles and the blocks look for readers |
| `Data/Entities.cs` | The classes |
| `Data/SampleData.cs` | The sample data. It moves along with the calendar at each start, so something is always planned. Records that you add stay where they are |
| `Program.cs` | The database, the panel and its address |

Uploaded pictures go to the folder `kalvato-files`. [Going live](https://kalvato.com/guide/going-live) shows how to keep them somewhere else.

## Before you use it for real

- Add [your sign-in](https://kalvato.com/guide/sign-in) and say who may open the panel. Outside the Development environment, the app does not start until you do.
- If readers can sign in too, check in `Site/SitePages.cs` that the person is an editor before it shows a preview.
- Delete `SampleData.cs`, the folder `Data/Pictures` and the `SampleClock` in the `DbContext`, and create the tables with EF Core migrations.

To start over with fresh data, delete the database `KalvatoMagazine` (`docker compose down -v` with Docker) and run the app again.
