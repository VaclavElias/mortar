# M1, items for one user

The plan for the first milestone that stores anything: one signed-in user, their inbox, projects, labels and items, in the list view. Written 2026-12-04; nothing here is built. The decisions it stands on are D1 to D26 in [foundation.md](foundation.md); the queue is [../now.md](../now.md).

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
src/Mortar                   the Blazor Web App: pages, components, sign-in endpoints
tests/Mortar.Tests           xUnit v3 on Microsoft Testing Platform, against LocalDB
```

References run one way: `Mortar` to `Mortar.Services` to `Mortar.Infrastructure` to `Mortar.Domain`. This is layered rather than strict onion: with no repository layer (D8), a service uses the `DbContext` directly, so it must reference the project that holds it. The domain stays free of EF Core, which is the part of onion that pays off. Shared settings (target framework, nullable, implicit usings) move to a root `Directory.Build.props`.

## Schema

One script, `sql/001-initial.sql`, creates everything M1 needs. Each script ends by inserting its number into `SchemaVersions`, so you and the tests can see what a database has.

| Table | Columns | Notes |
|---|---|---|
| `Users` | `Id`, `DisplayName`, `Email`, `AvatarUrl`, `CreatedAt` | |
| `UserLogins` | `Provider`, `ProviderKey`, `UserId` | Primary key on the first two (D4) |
| `Projects` | `Id`, `OwnerId`, `Name`, `IsInbox`, `CreatedAt` | A filtered unique index allows one inbox per owner (D16) |
| `Labels` | `Id`, `ProjectId`, `Name`, `Colour` | Unique on project and name (D17) |
| `Items` | `Id`, `OwnerId`, `Title`, `Body`, `IsDone`, `IsStarred`, `IsArchived`, `CreatedAt`, `UpdatedAt` | `Body` is Markdown |
| `ItemProjects` | `ItemId`, `ProjectId` | An item always has at least one row (D16) |
| `ItemLabels` | `ItemId`, `LabelId` | The service checks the label's project is one of the item's |
| `DataProtectionKeys` | As the EF Core key store expects | D7 |
| `SchemaVersions` | `Version`, `AppliedAt` | |

Times are UTC in `datetime2(3)`. `ProjectMembers` waits for M3 and arrives in its own script.

The mapping is checked, not trusted: a test builds a database from the scripts and reads and writes every entity through the `DbContext`, so a column the script and the model disagree on fails a test.

## Sign-in

- `AddAuthentication().AddCookie().AddGoogle()`; the client ID and secret come from user secrets (`Authentication:Google:ClientId`, `Authentication:Google:ClientSecret`).
- Minimal API endpoints `/auth/sign-in` (challenge) and `/auth/sign-out` (D5).
- On the first sign-in, `UserService` creates the `User`, the `UserLogin` and the user's inbox with its default labels, in one transaction. The cookie carries Mortar's user id, not Google's.
- Every page requires a signed-in user; an anonymous visitor sees a sign-in page.
- A scoped `CurrentUser` gives services the user id. Every query filters on it; there is no query without an owner.
- Data Protection keys are stored through the `DbContext` (D7).

## Services

| Service | Does |
|---|---|
| `UserService` | Find or create the user at sign-in; create the inbox |
| `ProjectService` | List, create, rename, delete a project; never the inbox |
| `LabelService` | List, create, rename, recolour, delete a project's labels; create the default set |
| `ItemService` | Capture, edit, done, star, archive, delete; add to and remove from a project (D23); set labels; the list queries: inbox, project, starred, archive, by label |

Each method creates its own context from `IDbContextFactory` and takes a `CancellationToken`.

## Pages

| Route | Shows |
|---|---|
| `/` | The inbox: a quick-add box, then the list |
| `/projects/{id}` | A project's items, with its labels as a filter and a settings menu (rename, labels, delete) |
| `/starred`, `/archive` | Those items across all projects |
| `/sign-in` | The sign-in page for an anonymous visitor |

The list row: a done checkbox, a star, the title, the labels and other projects as chips, the date. Selecting rows shows a bulk bar (done, archive, add to project). Opening a row shows the item in a Bootstrap `dialog` with its title, body, projects and labels. The sidebar lists the projects and has "New project"; the top bar shows the user with a sign-out menu.

## Steps

Each step is one reviewable change, built and left uncommitted for you; the next starts after you commit.

1. **Split the solution.** The three new projects and the test project, empty but wired; `Directory.Build.props`. Validation: the solution builds with no warnings; one placeholder test runs.
2. **Schema and model.** `sql/001-initial.sql`, the entities, `MortarDbContext`, the LocalDB connection string, the test fixture that builds a database from the scripts, the mapping test. You run the script on your development database.
3. **Sign-in.** Google, the cookie, the endpoints, `UserService`, the inbox at first sign-in, the Data Protection keys, the sign-in page and the user menu. You create the Google OAuth client and put its ID and secret in user secrets.
4. **Items in the inbox.** Quick add, the list, done, star, archive; the Starred and Archive pages.
5. **Projects.** Create, rename, delete; the project page; an item in several projects, with the inbox rule (D23).
6. **Labels.** Per project with the default set; chips on the row; the label filter.
7. **The item dialog and bulk actions.** Edit the title and the Markdown body, change projects and labels; select rows and act on them.

After step 7 this plan is reduced to what stayed open, and the instruction file's "(planned)" sections are rewritten to describe what exists.

## Open questions

Each has my recommendation first; answer under the question as before.

- **Q10, the keys.** Recommended: `int` identity columns. They are simple to write by hand in SQL and short in a URL. A version 7 GUID sorts by time in .NET but not in SQL Server, which orders `uniqueidentifier` by its last bytes, so it fragments the index like a random GUID. A GUID would only matter for merging databases or hiding counts.
- **Q11, the web project's name.** Recommended: keep `Mortar`. The alternative is `Mortar.Web`, consistent with the others at the cost of a rename now.
- **Q12, signing in without Google.** Recommended: a development-only endpoint, `/auth/dev-sign-in`, that signs in a fixed local user and exists only when the environment is Development. It lets steps 4 to 7 and any browser check run before the Google client exists. Without it, step 3 waits on the Google client.
- **Q13, Markdown.** Recommended: render the body with Markdig, a small, widely used package, with HTML in the source disabled. The alternative is plain text in M1 and Markdown later.
- **Q14, the default labels.** Recommended: `urgent`, `waiting`, `idea`, `someday`, since a project here is not only software. GitHub's own set (`bug`, `enhancement`, ...) arrives with a linked repository in M4.
- **Q15, deleting.** Recommended: deleting an item is permanent, since archive already exists as the soft option; deleting a project moves its items that have no other project back to the inbox and deletes nothing else.