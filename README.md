# Mortar

Mortar is an open-source app for managing everything you're working on - personal, work, home, or anything else - in one place.

Most tools force each task into a single project. Mortar doesn't: an item lives once and can belong to as many projects as it needs, the same way a Gmail message can carry several labels.

> [!NOTE]
> Mortar is early in its development. The core works, sharing included; sync is not built yet, and breaking changes still happen.

## What works today

- One list for everything - a fast, Gmail-style list with an inbox where an item is captured in one line, a list or a checklist for its notes included (`Trip: [] Ferry [] Passport`)
- Items in multiple projects - no duplicates, no choosing where something "really" belongs
- Notes in Markdown - with done, star and archive, on one item or on several at once, and an item of yours deleted for good when it was a mistake
- Search - every word you type, looked for in titles and notes, the archive included, and narrowed with `label:`, `project:`, `in:inbox`, `in:archive` and `is:starred`
- Keyboard shortcuts - J and K through a list, a letter for each action, and ? for all of them
- Labels - a set per project, each with a colour, to filter a list and to find an item again across projects
- Cards - every project as a card of its items, grouped into views; a card stays in the column and the place you drag it to, at each width of the window, and an item is dragged from one project to another
- Sharing - invite others to a project by a link, to edit or only to look
- Colours - thirteen to pick from, one per project and per label, a main colour of your own, and light and dark
- Seasons - preview the park with the leaf on the welcome page. In your account menu, follow the calendar, pick a season, turn off motion or hide the artwork
- A read-only demo - look round a filled-in Mortar without an account

## Planned

- Saved searches
- Sync - link a project to GitHub Issues or Azure DevOps and keep items in step

## Run it

Mortar needs the [.NET 11 SDK](https://dotnet.microsoft.com/download) and a SQL Server database; in development that is a LocalDB database called `Mortar`.

Create the database once. [sql/001-initial.sql](sql/001-initial.sql) holds the whole schema and is run against an empty database:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "CREATE DATABASE Mortar"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -I -b -i sql\001-initial.sql
```

Without `sqlcmd`, create an empty database with any SQL tool and run the script's text there. For another server or another name, set `ConnectionStrings:Mortar`. A later change to the schema comes as the next numbered script in `sql/`: run each once, in its order.

Then start Mortar and open https://localhost:7291:

```bash
dotnet run --project src/Mortar.Web
```

The welcome page offers a development sign-in, which needs nothing more, and "Demo (read only)", a filled-in example that nothing can be saved to; `Demo:Enabled` switches it on and off. Signing in with Google or with a personal Microsoft account needs your own OAuth client for each, with its secret in an Azure Key Vault: set `KeyVault:Enabled` to `true` and `KeyVault:VaultUri` to your vault in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), not in `appsettings.json`.

The park follows the northern seasons by month in UTC. Set `Season:Current` to `Automatic` (the default), `Spring`, `Summer`, `Autumn` or `FirstSnow` to choose what visitors see. Signed-in users can choose their own. `None` switches the artwork off for everyone. Set `Season:DriftingLeaves` to `0` to keep the park still.

## Built with

- Blazor Web App with interactive server rendering, on .NET 11
- Bootstrap 6
- EF Core on SQL Server, with LocalDB in development
- Sign-in with Google or a personal Microsoft account, on cookie authentication

## Contributing

The project is too young for outside contributions to land smoothly, but issues and ideas are welcome. Commit messages follow [.github/git-commit-instructions.md](.github/git-commit-instructions.md), and the roadmap is [notes/now.md](notes/now.md).

## Licence

[MIT](LICENSE)