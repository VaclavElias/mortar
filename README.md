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
- Cards - every project as a card of its items, grouped into views and in an order of your own, with drag and drop between projects
- Sharing - invite others to a project by a link, to edit or only to look
- Colours - thirteen to pick from, one per project and per label, a main colour of your own, and light and dark
- Seasons - preview the park with the leaf on the welcome page. In your account menu, follow the calendar, pick a season, turn off motion or hide the artwork
- A read-only demo - look round a filled-in Mortar without an account

## Planned

- Cards that stay in the column where you put them, for each number of columns
- Saved searches
- Sync - link a project to GitHub Issues or Azure DevOps and keep items in step

## Run it

Mortar needs the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/Mortar.Web
```

Then open https://localhost:7291.

Mortar needs a SQL Server database built from the scripts in `sql/`; in development that is a LocalDB database called `Mortar`. Signing in with Google or with a personal Microsoft account needs your own OAuth client for each, with its secret in an Azure Key Vault. Without one, set `KeyVault:Enabled` to `false` and use the development sign-in on the welcome page. In development the welcome page also offers "Demo (read only)", a filled-in example that nothing can be saved to; `Demo:Enabled` switches it on and off.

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