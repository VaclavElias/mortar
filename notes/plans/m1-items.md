# M1, items for one user

The plan for the first milestone that stores anything: one signed-in user, their inbox, projects, labels and items, in the list view. Written 2026-12-04; steps 1 to 4 are built. The decisions it stands on are D1 to D26 in [foundation.md](foundation.md); the queue is [../now.md](../now.md).

## Goal

After M1 you can sign in with Google, capture an item in the inbox, mark it done, star it, archive it, sort it into one or more projects, label it, and find it again by project, label, star or archive. Everything is yours alone: sharing is M3, the card view M2, sync M4.

## Out of scope

Sharing and project members, the card view, saved views, keyboard shortcuts, search, due dates, GitHub and Azure DevOps, hosting.

## Solution layout

```text
Mortar.slnx
sql/                         hand-written scripts, numbered: 001-initial.sql, 002-...
src/Mortar.Domain            entities and enums; references nothing
src/Mortar.Infrastructure    MortarDbContext and the entity configurations (EF Core, SQL Server)
src/Mortar.Services          ItemService, ProjectService, LabelService, UserService; AddMortarServices
src/Mortar.Web               the Blazor Web App: pages, components, sign-in endpoints
tests/Mortar.Tests           xUnit v3 on Microsoft Testing Platform, against LocalDB
```

References run one way: `Mortar.Web` to `Mortar.Services` to `Mortar.Infrastructure` to `Mortar.Domain`. This is layered rather than strict onion: with no repository layer (D8), a service uses the `DbContext` directly, so it must reference the project that holds it. The domain stays free of EF Core, which is the part of onion that pays off. Shared settings (target framework, nullable, implicit usings) are in the root `Directory.Build.props`; `tests/Directory.Build.props` imports it and adds the test packages. Built in step 1.

## Schema

`sql/001-initial.sql` creates the tables M1 was planned with, `sql/002-views-colours-settings.sql` adds what step 5.2 needed, and `sql/003-label-colours.sql` changes the values of `Labels.Colour` for step 6. Each script ends by inserting its number into `SchemaVersions`, so you and the tests can see what a database has.

| Table | Columns | Notes |
|---|---|---|
| `Users` | `Id`, `DisplayName`, `Email`, `AvatarUrl`, `Settings`, `CreatedAt` | `Settings` is JSON (script 002) |
| `UserLogins` | `Provider`, `ProviderKey`, `UserId` | Primary key on the first two (D4) |
| `Projects` | `Id`, `OwnerId`, `Name`, `IsInbox`, `Colour`, `CreatedAt` | A filtered unique index allows one inbox per owner (D16) |
| `Labels` | `Id`, `ProjectId`, `Name`, `Colour` | Unique on project and name (D17); `Colour` is one of the eight colour names (script 003) |
| `Items` | `Id`, `OwnerId`, `Title`, `Body`, `IsDone`, `IsStarred`, `IsArchived`, `CreatedAt`, `UpdatedAt` | `Body` is Markdown |
| `ItemProjects` | `ItemId`, `ProjectId` | An item always has at least one row (D16) |
| `ItemLabels` | `ItemId`, `LabelId` | `ItemService` checks the label's project is one of the item's, and takes a label off when the item leaves its project |
| `Views` | `Id`, `OwnerId`, `Name` | Script 002 |
| `ViewProjects` | `ViewId`, `ProjectId` | Script 002 |
| `DataProtectionKeys` | As the EF Core key store expects | D7 |
| `SchemaVersions` | `Version`, `AppliedAt` | |

Every `Id` is an `int` identity column (Q10). Times are UTC in `datetime2(3)`. `ProjectMembers` waits for M3 and arrives in its own script.

A script is one batch in one transaction and refuses to run twice. To set up the development database once:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "CREATE DATABASE Mortar"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d Mortar -b -i sql\001-initial.sql
```

Deleting a user does not cascade to projects and items (SQL Server refuses the two cascade paths to `ItemProjects`); a service that deletes a user will delete those first. `DataProtectionKeys` is mapped by the Data Protection package's own entity.

The mapping is checked, not trusted: a test builds a database from the scripts and reads and writes every entity through the `DbContext`, so a column the script and the model disagree on fails a test.

## Sign-in

- `AddAuthentication().AddCookie().AddGoogle()`; the client ID and secret are read from configuration as `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret`.
- The secret lives in Azure Key Vault (the maintainer's choice, 2026-12-05), loaded the way Twenty360 does it: when `KeyVault:Enabled` is true, `Program.cs` checks that `KeyVault:VaultUri` is an absolute HTTPS address and adds the vault to configuration before any service is registered, with `VisualStudioCredential` in Development and the system-assigned managed identity elsewhere. A vault secret is named with `--` for `:`, so `Authentication--Google--ClientSecret`. The package is `Azure.Extensions.AspNetCore.Configuration.Secrets`. With `KeyVault:Enabled` false the app still starts, and only the development sign-in works.
- Minimal API endpoints `/auth/sign-in` (challenge) and `/auth/sign-out` (D5), and in Development only `/auth/dev-sign-in`, which signs in a fixed local user (Q12).
- On the first sign-in, `UserService` creates the `User`, the `UserLogin` and the user's inbox with its default labels, in one transaction. The cookie carries Mortar's user id, not Google's.
- Every page requires a signed-in user; an anonymous visitor sees a sign-in page.
- A scoped `CurrentUser` gives services the user id. Every query filters on it; there is no query without an owner.
- Data Protection keys are stored through the `DbContext` (D7).

Built in step 3 as written, with these details: Google is added only when both its client ID and secret are configured; the sign-in page is static and the other pages interactive; the cookie is `Mortar.Auth`, lasts 30 days and slides; a later sign-in refreshes the name, email and avatar from the provider. A second provider needs no schema change, only a "connect another account" action for a signed-in user; accounts are never linked by email address.

Open after step 3:

- A cookie whose user no longer exists is rejected since step 4. The check is one query on every authenticated request, static files included; if that shows up when hosted, check only every few minutes.
- The keys in `DataProtectionKeys` are not encrypted at rest, and ASP.NET Core logs a warning about it. Encrypting them with a Key Vault key is a hosting decision.
- `appsettings.Development.json` turns the vault on with the maintainer's vault address. A contributor without access sets `KeyVault:Enabled` to false and uses the development sign-in.

## Services

| Service | Does |
|---|---|
| `UserService` | Find or create the user at sign-in; create the inbox |
| `ProjectService` | List, create, rename, delete a project; never the inbox |
| `LabelService` | List, create, rename, recolour, delete the labels of a project or of the inbox; the distinct names for the sidebar, each with the colour its labels share |
| `ItemService` | Capture, edit, done, star, archive, delete; add to and remove from a project (D23); set labels; the list queries: inbox, project, starred, archive, by label |

Each method creates its own context from `IDbContextFactory` and takes a `CancellationToken`.

## Pages

| Route | Shows |
|---|---|
| `/` | The inbox: a quick-add box, then the list |
| `/projects/{id}` | A project's items, with its labels as a filter and their editing above the list, and a settings menu (colour, views, rename, delete) |
| `/labels/{name}` | The items of every project that carry a label of that name |
| `/starred`, `/archive` | Those items across all projects |
| `/sign-in` | The sign-in page for an anonymous visitor |

The list row: a square box that selects it, a round one for done, a star, the title, the labels and other projects as chips, the date. The bar above the list acts on the selected rows (done, archive, add to project). A click on a title shows the item in a Bootstrap `dialog` with its title, its notes, its projects and its labels. The sidebar lists the projects and has "New project"; the top bar shows the user with a sign-out menu.

## Steps

Each step is one reviewable change, built and left uncommitted for you; the next starts after you commit.

1. ✅ **Split the solution** (2026-12-05, committed). The web project renamed to `Mortar.Web`; `Mortar.Domain`, `Mortar.Infrastructure`, `Mortar.Services` with `AddMortarServices`, and `tests/Mortar.Tests`; `Directory.Build.props` and `global.json`. Validation: the solution builds with no warnings, 2 tests pass, the app runs with its styles under the new name.
2. ✅ **Schema and model** (2026-12-05, committed). `sql/001-initial.sql`, the entities, `MortarDbContext`, the LocalDB connection string in `appsettings.Development.json`, the test fixture that builds a database from the scripts, the mapping tests. Validation: build with no warnings, 8 tests pass, 4 of them against LocalDB. You run the script on your development database.
3. ✅ **Sign-in** (2026-12-05, committed). Google, the cookie, the endpoints, `UserService`, the inbox at first sign-in, the Data Protection keys, the Key Vault loading, the development sign-in, the sign-in page and the user menu. Validation: build with no warnings, 14 tests pass; the development sign-in, the user menu and sign-out checked in the browser in light and dark; the redirect to Google checked, the return from Google not.
4. ✅ **Items in the inbox** (2026-12-05, committed). Quick add, the list, done, star, archive; the Starred and Archive pages; a cookie without a user is rejected. A done item stays in its list, struck through, until it is archived; an archived item leaves the inbox and the starred list and shows only in the archive. Validation: build with no warnings, 23 tests pass; adding, done, star, archive and moving back checked in the browser at desktop and 375px width, in light and dark.
    - ✅ **4.1, colours** (2026-12-05, committed). `wwwroot/palette.css` over the shipped Bootstrap: six roles recoloured, `theme-slate` and `theme-brick` added, no build step. Validation: build with no warnings; every theme checked in the browser in light and dark.
    - ✅ **4.2, seasons** (2026-12-05, committed). The autumn artwork behind the sign-in page and in a footer strip of the shell, switched by `Season:Current`; `favicon.svg`. Validation: build with no warnings; both places checked in the browser in light and dark.
5. ✅ **Projects** (2026-12-05, committed). Create, rename, delete; the project page; an item in several projects, with the inbox rule (D23). Brought forward from M2: a first cards page, `/cards`, with every project as a card and an item dragged between cards. Dragging moves the item; the projects menu on a row adds and removes. Validation: build with no warnings, 34 tests pass; projects, the menu, the drag, rename and delete checked in the browser.
    - ✅ **5.1, review changes** (2026-12-05, committed). Done items below the open ones in every list and card; on a card an add button with its box, an archive button per item and less padding; primary constructors in the code-behind files. Validation: build with no warnings, 35 tests pass; the card's add box, the order and the archive button checked in the browser.
    - ✅ **5.2, views, colours and settings** (2026-12-05, waiting on your review). Views that group projects on the cards page, a colour per project, the user's main colour; needs `sql/002-views-colours-settings.sql`. Validation: build with no warnings, 46 tests pass; all three checked in the browser in light and dark.
    - ✅ **5.3 and 5.4, review changes** (2026-12-05, committed). One header row for every page; the sidebar's hover, row menus, add boxes and views; pages that follow a change made in the sidebar; the footer line, on the sign-in page too; a coloured dragged item; vertical dots.
6. ✅ **Labels** (2026-12-05, waiting on your review). Per project with the default set; badges and a labels menu on the row; the label filter and the labels' editing above a project's list and the inbox; a page per label name, listed in the sidebar; needs `sql/003-label-colours.sql`. Step 6.1 added dragging a label's chip onto an item and three ways to show labels on a card, kept in `UserSettings.CardLabels`; all three stay. Step 6.2 coloured the label icons in the sidebar. Not built: an add button or row menus for labels in the sidebar, since a label is made in its project; accepted for now. Validation: build with no warnings, 56 tests pass; checked in the browser in light and dark.
7. ✅ **The item dialog and bulk actions** (2026-12-06, waiting on your review). `ItemDialog`, opened from a title in a list or on a card: the title, the notes as Markdown through `MarkdownRenderer` (Markdig, HTML in the source disabled, links checked), projects and labels as chips. A bar above every list selects rows and marks them done, archives them or adds them to a project. Validation: build with no warnings, 70 tests pass; checked in the browser at 1280px and 375px, in light and dark.

After step 7 this plan is reduced to what stayed open, and the instruction file's "(planned)" sections are rewritten to describe what exists.

## Views, colours and settings

Built in step 5.2 from three ideas in the maintainer's review of step 5; `sql/002-views-colours-settings.sql` holds the schema.

- **Views.** A view is a named set of projects, `Views` and `ViewProjects`. "All" is not a row: it is the cards page with no view chosen. The inbox is in every view. A view's projects are ticked from the cards page or from a project's menu, on its page or in the sidebar. The sidebar lists the views too, each a link to its cards. There is no `SortOrder` column, which the proposal had: views list in the order they were created until reordering is wanted. This is the smaller half of M2's saved views (a filter with a layout); the table is named for that and can grow a filter.
- **Colours.** `Colour` is an enum of the palette's eight names, stored by name. `Projects.Colour` is nullable. `Labels.Colour` is the same enum since step 6, never null: a new label starts slate.
- **Settings.** `Users.Settings` is one JSON object, mapped as a complex type, so a new setting is a property on `UserSettings` and needs no script. The first is `PrimaryColour`; `CardLabels` is the second.

Open:

- The sidebar does not show a project's colour: Bootstrap has no utility that colours text by the current theme, so it needs a small class.
- Placing a project in a chosen column of the cards page; it would be a position per project in `ViewProjects`.

## Settled questions

Answered by the maintainer on 2026-12-05.

| # | Question | Answer |
|---|---|---|
| Q10 | The keys | `int` identity columns |
| Q11 | The web project's name | `Mortar.Web` (renamed in step 1) |
| Q12 | Signing in without Google | A development-only `/auth/dev-sign-in` endpoint |
| Q13 | Markdown | Markdig, with HTML in the source disabled |
| Q14 | The default labels | `urgent`, `waiting`, `idea`, `someday` |
| Q15 | Deleting | An item is deleted for good; deleting a project moves its items that have no other project back to the inbox |