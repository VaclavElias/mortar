# Copilot for Mortar

These repository instructions guide GitHub Copilot, Claude and similar AI assistants working on Mortar. `CLAUDE.md` and `AGENTS.md` point here; this file is the single source.

> [!NOTE]
> Mortar is at the very start. Breaking changes are acceptable when they move the project forward; call them out clearly.

This file holds the conventions and says where to look. How a part works is said beside its code: in the summary of the type that owns it, or in the comment that opens a component. Read that before changing the part; [Maintenance](#maintenance) says what goes where.

## Project overview

Mortar is an open-source app for managing personal, work, home or any other projects in one place. An item lives once and can belong to several projects, the way a Gmail message carries several labels. It has a Gmail-style list with an inbox, labels, and a view of the projects as cards the user arranges. A project can be shared with other users, and later linked to GitHub Issues or Azure DevOps.

- **Runtime:** .NET 11, nullable reference types and implicit usings enabled.
- **UI:** Blazor Web App with interactive server rendering, Bootstrap 6 (alpha); see [Bootstrap 6](#bootstrap-6).
- **Data:** EF Core on SQL Server only for now: LocalDB in development and tests, Azure SQL when hosted. The schema is hand-written SQL scripts under `sql/`, not EF Core migrations.
- **Authentication:** cookie authentication with Google and Microsoft (personal accounts) as the external providers; no ASP.NET Core Identity. See [Authentication](#authentication).
- **Hosting:** an Azure web app, deployed by a workflow the maintainer runs by hand.

"Planned" means decided and not built. What is agreed for a planned part is in [notes/decisions.md](../notes/decisions.md). Do not write code that assumes a planned part exists; check the tree first.

## Repository structure

- `src/Mortar.Web`: the Blazor Web App. `Program.cs` is the composition root. `Authentication` holds the cookie and the providers, the `/auth` endpoints and what tells the services who they work for; `Configuration` the Key Vault loading, `AppOptions` and `DemoBuilder`; `Export` the endpoint that downloads the user's items. `Components/Layout` is the shell and `SignInLayout`, `Components/Pages` the routable pages, `Components/Shared` the reusable components with the small classes that hold their state, `Components/Seasons` the park artwork. `Styles` is the Sass the stylesheet is compiled from, `wwwroot` the static assets.
- `src/Mortar.Services`: whatever reads or writes the database or needs the host: the services and queries a page is given, `Access`, `CurrentUser`, and the internal helpers that only a service uses. `AddMortarServices` registers them. Its files are in folders by area (`Cards`, `Demo`, `Items`, `Projects`, `Users`) and in one namespace.
- `src/Mortar.Core`: what needs neither the database nor the host: the read models a page is handed, the results of a change, the rules of text, where the cards go, and `ChangeNotifier` with `ChangeRelay`. Folders by area and one namespace too. It references `Mortar.Domain` alone and has no EF Core. `Mortar.Services` and the tests see its internal members, so only a service calls `ChangeNotifier.Notify`.
- `src/Mortar.Infrastructure`: `MortarDbContext`, which maps the schema, and the clients for external systems, each in a folder and a namespace of its own (`AzureDevOps`).
- `src/Mortar.Domain`: the entities and enums; references nothing and stays free of EF Core.
- `sql/`: the schema as numbered, hand-written scripts. `001-initial.sql` holds the whole schema as it stood on 2026-12-26, when the maintainer had the eleven scripts until then made into one; a change is the next number. Each ends by recording its number in `SchemaVersions`.
- `tests/Mortar.Tests`: xUnit v3 on Microsoft Testing Platform (`global.json` selects it), with AwesomeAssertions. The tests that need no database are in `Core`, those of the services in `Services`; see [Tests](#tests).
- `notes/`: working documents for the maintainer and AI sessions. [notes/now.md](../notes/now.md) is the page to open first, [notes/decisions.md](../notes/decisions.md) holds what is decided and cannot be read from the code, and `notes/plans/` holds the plan of a piece of work while it is in hand; the folder is not there while there is none.
- `.github/`: this file and [git-commit-instructions.md](git-commit-instructions.md), the full commit message rules; `workflows` holds `mortar-app.yml`, the deployment, which is the maintainer's and run by hand, and `styles.yml`, which checks the compiled stylesheet.
- `Mortar.slnx`: the solution. `Mortar.ndproj` is its NDepend project; see [NDepend](#ndepend).

References run one way: `Mortar.Web` to `Mortar.Services`, that to `Mortar.Infrastructure` and to `Mortar.Core`, and each of those two to `Mortar.Domain`. `Mortar.Infrastructure` references `Mortar.Core` too, for the interface of an external system that it implements (`IExternalSource`). Do not add a reference in the other direction: nothing in `Mortar.Core` or `Mortar.Domain` knows EF Core, SQL Server or the host.

The target framework, nullable and implicit usings are set once, in the root `Directory.Build.props`, so a project file that lacks them is not missing anything. MSBuild reads only the nearest `Directory.Build.props`: `tests/Directory.Build.props` imports the root one, and any new nested file must do the same.

### Where to look

Open these before changing an area; each type's summary says how its part works and why.

| Area | Open first |
|---|---|
| A list of items: rows, selection, the bar above | `ItemList`, `ItemRow`, `ItemListBar`, `ListedItems`, `ShownOrder`, `ItemQueries` |
| The item's dialog and saving its text | `ItemDialog`, `TitleBox`, `ItemDraft`, `ItemTextWriter`, `Turns`, `TextConflict`, `UnsavedDrafts`, `DraftBar` |
| The cards page | `Pages/Cards`, `Board`, `BoardQueries`, `CardGrid`, `ProjectCard`, `CardItem`, `CardDrag`, `CardAddBoxes`, `CardOptions`, `ViewTabs` |
| Where the cards stand | `CardPlaces`, `ArrangedColumns`, `CardMoves`, `CardArrangementService`, `ShownCards`, `BreakpointWatcher` |
| A change told to pages and to other windows | `ChangeNotifier`, `ChangeNotice`, `DataChange`, `ChangeRelay`, `OtherWindows`, `LatestRequest`, `NewItemsLine`, `RefreshButton` |
| Adding an item | `CapturedText`, `CaptureHint`, `NewItemDialog`, `ItemService.CaptureAsync`, `wwwroot/boxes.js` |
| Notes as Markdown | `ItemNotes`, `MarkdownRenderer`, `NotesHint`, `ItemMarkdown` |
| Where an item is, and its labels | `ItemPlacementService`, `ItemPlaces`, `ItemProject`, `LabelService`, `LabelBar`, `LabelDrag`, `LabelGroups` |
| Who sees and who changes what | `Access`, `Summaries`, `SharingService`, `Pages/Members`, `Pages/Invitation` |
| Search | `SearchBox`, `SearchAddress`, `SearchQuery`, `SearchPattern`, `Pages/Search` |
| The sidebar | `NavMenu`, `NavCount`, `ProjectMenu`, `OpenCounts` |
| The keys | `wwwroot/shortcuts.js`, `ShortcutsDialog` |
| Settings, colours, density | `UserSettings`, `UserSettingsService`, `Colour`, `ColourPicker`, `App.razor`, `wwwroot/app.css`, `Pages/Theme` |
| The seasons | `Seasons`, `SeasonArt`, `SeasonPicker`, `Components/Seasons` |
| Signing in | `AuthenticationExtensions`, `MortarPrincipal`, `CurrentUser`, `UserService`, `Pages/Welcome` |
| The demo and a read-only user | `DemoService`, `DemoContent`, `DemoBuilder`, `ReadOnlyUser`, `DemoRefusal` |
| The account: deleting, export, import | `AccountService`, `UserData`, `ItemTransferService`, `Csv`, `ExportEndpoints`, `Pages/Account` |
| Subtasks | `SubtaskService`, `Subtask`, `SubtaskMove`, `SubtaskRows`, `ItemSubtasks`, `SubtaskDrag`, `OpenSubtasks`, `RowLook`, `Access.OfTheirOwn`, `sql/002-subtasks.sql` |
| Azure DevOps sprints in a project, a trial | `ExternalSprintQueries`, `IExternalSource`, `AzureDevOpsClient`, `AzureDevOpsOptions`, `ExternalSprintList` |
| The scripts and their tests | `sql/`, `UpgradeTests`, `SchemaMappingTests`, `DatabaseFixture` |

### NDepend

The results go to `NDependOut/`, which is ignored. An issue check is clean when it reports one issue alone: ND1407 on the assembly `Mortar.Domain`, a metric that a small domain project with no dependencies cannot meet, left as it is by the maintainer's decision. Do not add interfaces or references to the domain to satisfy it. An issue that is accepted is suppressed in `src/Mortar.Web/GlobalSuppression.cs`, for every project, with its reason; that file says how. What trips it most:

- A type has at most 20 methods and 15 fields, a constructor at most seven parameters (ND1004) and a type at most 200 statements (ND1000). Something new goes in the smaller type it belongs to, or in a class of its own, as `CardDrag` is for the cards page.
- A collection expression that the compiler must make a type for, such as `[item.Id]` given to an `IReadOnlyCollection<int>`, puts that type in the assembly's global namespace, and in `Mortar.Web` NDepend then reports a cycle of namespaces (ND1401). `ItemService` keeps an overload for one id for that reason.
- A private nested class gets a written-out `internal` constructor and `internal` members: a primary constructor or a public member on it is reported (ND1807).
- `Mortar.Core` and `Mortar.Services` are each one namespace over their folders: a folder gets no namespace of its own, which would make a cycle.
- ND2001 is off: it disagrees with the `_camelCase` of static fields.

## Build, run and test

```bash
dotnet build Mortar.slnx
dotnet run --project src/Mortar.Web          # https://localhost:7291
dotnet test --project tests/Mortar.Tests/Mortar.Tests.csproj
npm run css --prefix src/Mortar.Web         # after a change to Styles; npm install there first, once
```

The databases read committed rows by snapshot (`READ_COMMITTED_SNAPSHOT ON`), as Azure SQL does from the start: a read takes no lock and waits for no row that is being written. `DatabaseFixture` sets it for the tests; a development database made new is set by hand, `ALTER DATABASE Mortar SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE`. A test that needs a read to wait holds a change of the table, not a lock on its rows (`DatabaseErrorsTests`).

Validate a change with a build that has no warnings and the tests, and say so when a change was not run in the browser. `dotnet test` needs `--project`, and filters are xUnit's (`--filter-class`, `--filter-method`). Check the test count, not only the exit code: a filter that matches nothing still passes. The database tests use `(localdb)\MSSQLLocalDB`; set the environment variable `MORTAR_TEST_SQL_SERVER` to run them against another server, such as the instance's named pipe (`np:\\.\pipe\LOCALDB#...\tsql\query`) when a session cannot reach LocalDB by its name.

An AI session that runs the app itself, for a check in a browser, gives it a database of its own and switches the Key Vault off: `KeyVault__Enabled=false` beside `ConnectionStrings__Mortar`. The maintainer's user secrets switch the vault on in Development, and it is loaded last, so a connection string it holds wins over an environment variable: without the first variable the app can end up on the maintainer's own database. Make sure of the database before the first click, by a row the app wrote in it. When the maintainer has the app running, at `https://localhost:44339`, a session may use it for a check. It is on the hosted database, so the session signs in as the development user (`/auth/dev-sign-in`), makes sure of that on the account page, which says "Local developer", before it adds or changes anything, and takes out what it added. A build of the session's own keeps to a database of its own.

## Working norms

- **Leave finished work uncommitted.** The maintainer reviews file by file and commits what is approved. Never commit, push or open a pull request.
- Read [notes/now.md](../notes/now.md) and what it links for the work in hand before substantive work, and update the notes afterwards (see [Notes and work queue](#notes-and-work-queue)). The user's current request takes precedence over the queue.
- Inspect the existing implementation before proposing changes; do not invent APIs or patterns that are not in the repository.
- Keep changes focused. List nearby cleanup ideas as suggestions with a reason and an effort; apply them only after confirmation. Flag an obvious bug, a missing disposal or an async mistake with its severity.
- Reuse existing services, extensions and components. Search for one before adding a helper, a wrapper, a base class or a package.
- Do not introduce an unrelated framework or a large library (a component suite, a mediator, a repository layer) unless asked.
- Use descriptive, real-word identifier names. Single-letter names are for short-lived loop indices only.
- **Raise the version with the work.** `App:Version` in `src/Mortar.Web/appsettings.json` has four numbers, `0.1.0.0`, and the footer shows it. The first is the maintainer's. Raise one of the other three once for each piece of work left for review, not for each edit: the last for a fix or a small change, the third for a new feature or a step of a plan, the second when a milestone is finished; the numbers to the right of the one raised go back to 0. A change to the notes or the instructions alone raises nothing. Say the new version in the handoff.
- Never put a secret in `appsettings*.json`. Local secrets go in user secrets; a client ID and a callback path are public and can stay in configuration.
- The section `AzureDevOps` of configuration, all of it, is kept in user secrets or the Key Vault: the organisation, the project and the sprints are a company's names and the token is a secret. None of it goes in `appsettings*.json`, a test, the notes or a commit; tests and browser checks use made-up work items. A work item read from outside is an `ExternalItem`, never an `ItemSummary`, and is handed to the one user it was read for.

## Coding style and conventions

`.editorconfig` sets only the spelling languages, the encoding, the line endings and the whitespace; everything else is the Visual Studio default. The style rules below are not enforced by tooling, so follow them by hand.

- `Mortar.Core`, `Mortar.Services`, `Mortar.Web` and `Mortar.Tests` each have a `GlobalUsings.cs` for the namespaces nearly every file needs (`Mortar.Domain`, `Mortar.Core`, `Mortar.Services`, EF Core, the components namespace). Do not repeat those in a file; add a namespace there only when most files of the project use it.
- Use the latest C# features where they improve clarity: file-scoped namespaces, target-typed `new`, pattern matching, collection expressions, raw string literals, `required`/`init`, the `field` keyword, primary constructors where they reduce boilerplate.
- Use `var` when the type is obvious from the right-hand side or it improves readability.
- Keep nullable-reference warnings at zero. Avoid the null-forgiving operator (`!`) unless the invariant is obvious or documented.
- One public type per file. Avoid `#region`. Partial classes are for Blazor `.razor.cs` code-behind and generated code only.
- Private and internal fields are `_camelCase`, a `static readonly` one included (`_pipeline`); constants are `PascalCase`.
- A type in `src` has an XML summary that says what it is for, and every XML comment block has a `<summary>`. A component says it in its code-behind's summary or in a `@* ... *@` comment that opens the `.razor` file; a page that is only a header and a list needs none.
- Comments describe the code as it is now. The story of a change goes in the commit message. When a reason is not obvious from the code, give it in one or two lines, beside the code it explains.
- Async-first: `async`/`await` with a `CancellationToken` on I/O; no sync-over-async. In Blazor code keep the UI context and use `InvokeAsync` when updating state from outside it.
- Prefer specific exception types and messages that say what is wrong and what to do. Do not catch `Exception` broadly, except at a known boundary.
- Validate arguments early (`ArgumentNullException.ThrowIfNull`).
- British spelling in documentation, comments and user-facing text ("colour", "normalise"); identifiers and framework names keep their own.
- No em dashes in documentation; use a colon, a comma or ` - `.

### Braces and short conditions

- Use braces for control-flow bodies by default, in Allman style, including single-statement loops and `if`/`else` branches.
- Braces may be left out only for a very short `if` that fits naturally on one line, typically a guard: `if (item is null) return;`.
- An `if`/`else if`/`else` chain keeps braces throughout. Never remove existing braces to save a line.

### Blank lines and logical groups

- A blank line separates logical steps, not every statement. Keep together the statements that perform one small operation: related declarations, paired state assignments, a lookup and its immediate use.
- Separate distinct phases (validation, loading, transformation, persistence, UI notification) with one blank line.
- A one-line `if` that returns (`if (item is null) return;`) has a blank line above and below it, also straight after the lookup it tests. The exceptions are the brace it stands next to, a comment of its own above it, and another such guard beside it.
- Keep related fields, `[Inject]` properties and `[Parameter]` properties contiguous; separate the groups, and separate methods, with one blank line.
- No blank line directly inside braces, inside a fluent chain, or between every service registration.

```csharp
_isLoading = true;
_errorMessage = null;

var items = await itemService.GetInboxAsync(token);
_items = items;
_selectedItem = items.FirstOrDefault();

_isLoading = false;
StateHasChanged();
```

## Blazor guidelines

- Blazor-first: no MVC or Razor Pages. Minimal API endpoints are for what a component cannot do, such as setting and clearing the cookie or sending a file.
- Pages declare their route with `@page` and live in `Components/Pages`; layouts live in `Components/Layout`.
- Keep pages and components thin: they orchestrate services and do not query the database.
- A simple component stays in one `.razor` file; a complex one uses `.razor` with a `.razor.cs` code-behind. A code-behind class takes its services through a primary constructor (`public partial class ViewTabs(ViewService viewService, NavigationManager navigation) : CancellableComponent`), not `[Inject]` properties.
- A component that calls a service inherits `CancellableComponent`, with `@inherits CancellableComponent` in the `.razor` file too, or the two halves disagree about the base class. It passes `DisposalToken` to every call that loads something (`Get...`). A call that changes something gets no token: a change the user made is stored whatever page is shown by then, and code after such a call that opens a page or runs a script asks `DisposalToken.IsCancellationRequested` first. Do not give a component a `CancellationTokenSource` of its own, do not catch the error of a query cancelled that way, which the base class drops, and add nothing to it but cancellation. A component that listens to an event overrides `Dispose(bool)`, stops listening and calls the base; one that is `IAsyncDisposable` calls `Dispose()` from `DisposeAsync`, since Blazor calls only the latter.
- **Bootstrap 6 classes first.** Style with Bootstrap's components and utilities; write a class of Mortar's own only where Bootstrap has none (a fixed size of the shell, a sticky offset), and say in a comment why. Prefer setting a component's `--bs-*` variable over overriding its rules. What remains goes in the component's `.razor.css`; `wwwroot/app.css` is for the few global rules and `Styles/custom.scss` for the colours.
- Do not write `cursor` in a component's stylesheet: Bootstrap 6 has no cursor utilities, and `app.css` holds the two rules there are, the grab cursor for whatever has `draggable="true"` and is no link, and `opens-item` for a title that opens its item.
- Keep JavaScript interop minimal; a collocated `.razor.js` module when it is needed. Put a JS interop call in a `try` that catches `JSDisconnectedException`; the build warns otherwise (BL0016). `FocusAsync` is such a call, and the build does not warn about it.
- Keys of sibling components must differ even between different components: two siblings keyed with the same number throw when the page renders, which the build does not catch. Give a key a prefix when a sibling is keyed by an id too (`card-{id}`, `column-{n}`, `header-{id}`).
- A page that is reused from one address to the next says that something is missing only from what it loaded for the address it shows: until then the old state belongs to the address before (`Cards.IsViewMissing`).
- What Blazor shows by itself is in Bootstrap's look: `Layout/ReconnectModal.razor` and the strip `#blazor-error-ui` in `MainLayout`. Blazor finds both by their ids and their parts by their classes, so keep those.
- A narrow screen gets another arrangement from the responsive classes, not from a second copy of the markup. Use `BreakpointWatcher` only where code must know the window's width, as the cards page does; what classes can do, classes do.

### Components to reuse

Do not write any of these out again; each one's comment says what it takes.

| For | Use |
|---|---|
| The top row of every page, with its buttons or tabs as child content; no `h1` of a page's own | `PageHeader`. A row that does more is a component around it (`ProjectHeader`, `ViewTabs`), given a key so an open box does not follow to another project or view |
| Content still being loaded; never a blank page, never a spinner of one's own | `Loading`; a page that cannot draw its header yet shows an empty `<PageHeader />` above it |
| Nothing to show, and a page that is not found | `EmptyState`, `NotFoundState` |
| A question before a delete, also "Leave" and "Take out" | `ConfirmDelete` |
| A modal dialog; no component opens a `<dialog>` as a modal itself, and Bootstrap's script is not imported for one | `ModalDialog`. One that changes things holds a `<DemoRefusal />`, since a modal covers the shell's |
| A choice inside a dialog, and one that is on or off in a menu | `ChoiceChip`, `MenuChoice` |
| A name typed in a row or a heading | `NameBox` |
| A label's badge, from an entity or a read model | `LabelBadge` |
| The round box that marks an item done | `DoneTick`; whoever shows the item takes the stored state from its answer and never turns its own copy round |
| An item's star | `StarButton` |
| An item's notes on a page; never a `MarkupString` any other way | `ItemNotes`; the hint that an item has notes is `NotesHint` |
| Writing to the clipboard; no component calls the browser's clipboard itself | `CopyButton`. A copy that has no button, as Ctrl+Click on an item's title, goes through `Clipboard.CopyAndAnnounceAsync`, and `CopiedLine` in the shell says how it ended |
| An icon | `Icon` with a value of `IconName`; add a shape there before reaching for an icon library |
| A colour to pick | `ColourPicker`, over the `Colour` enum |
| What a project's menu offers, on its page and in the sidebar | `ProjectMenu` |

### A change, and the pages that show it

- For communication across components prefer a scoped state service over a chain of cascading `EventCallback`s. `ChangeNotifier` is the example, one for the circuit: a service calls `Notify` after it stored a change, as a `ChangeNotice` with its `DataChange` kind and the items it touched, and a component hears `Changed`, picks the kinds it shows and reads again through `InvokeAsync`. Do not give a service an event of its own; add a kind to `DataChange` when none fits.
- The code that makes a change does not reload by itself: the page hears the notice and takes the answer in place, a row or a card's item keeping its place (`ListedItems`, `ShownOrder`, `Board.Following`). A component keeps the records it is handed and replaces them, never changes them.
- A load is asked for through `LatestRequest`: load into locals, ask `IsLatest`, then set the fields.
- What the user changes in another window is heard the same way, through `ChangeRelay`, with `ChangeNotice.IsFromElsewhere` set. Do not raise the notifier of another circuit any other way. A change from elsewhere that arrives while the user types in an add box or drags is held back behind `NewItemsLine`; what the user did in the window is never held. A component says one thing to the notifier itself, `Refresh`, which `RefreshButton` does.
- An item's title and notes are written through `ItemDraft` and `ItemService.SaveTextAsync` only, and the dialog's saves and loads go one at a time through its `Turns`. Do not tell an edit by comparing a box with the item that was loaded.

### Lists, items and cards

- A page that lists items passes a query of `ItemQueries` to `ItemList` and gives it the empty state. The row and its actions live in `ItemRow` only; the list keeps what spans rows; the bar above acts on the selected rows through the service methods that take several ids.
- Every list has the open items first and the done ones below, each group newest first; the archive lists the last archived first. A ticked item stays where it is for as long as the page is shown.
- What is typed in an add box goes to `ItemService.CaptureAsync` as it is, and `CapturedText` reads it. An add box has a `CaptureHint` under it, and its form has `data-add-box`: `wwwroot/boxes.js` empties the box in the browser as the form is sent, and the code that adds the item does not, since an answer that emptied the box would take with it what was typed meanwhile. A new way of typing goes in `CapturedText`, with `CapturedTextTests`, and in `ShortcutsDialog`.
- A key of a list is a `data-key` on a control, which `wwwroot/shortcuts.js` presses, and a line in `ShortcutsDialog`; the letters are Gmail's where it has one. Nothing of a key is in a component.
- Drag and drop uses the browser's own events, with no script: the source has `draggable="true"` and `@ondragstart`, the target `ondragover="event.preventDefault();"` as a plain attribute and `@ondrop`; `ProjectCard` with its `CardItem` is the example. It does not work on touch screens, so every drag has a menu that does the same. Style what is dragged with `:active`, not with a class set from an event. Firefox does not start a drag from a `button`, and opens a dropped link unless the target has `@ondrop:preventDefault="true"`.
- Where the cards stand is changed through `CardArrangementService` alone: a move is applied to the arrangement as it is stored, never written from the page's copy, and a new way to move a card goes in `CardMoves`. Something new that the cards page shows is read in `BoardQueries`, as a record of its own, and not by loading entities.
- A sidebar row that has actions is a `nav-row` (`NavMenu.razor.css`); rename and delete happen in the row, with `NameBox` and `ConfirmDelete`.
- Below `lg` the sidebar is a drawer, which `wwwroot/sidebar.js` closes when a link in it is followed; a button that should close it has `data-closes-drawer`. From `lg` up the bar's menu button takes the sidebar out of the page and then opens it as that drawer; the script says how, and swaps the dialog's `lg:drawer` for `drawer` itself, so do not bind that class. Do not put `data-bs-dismiss` on a link: Bootstrap cancels the click of a link that has it, and Blazor then does not navigate.

### Settings, colours and the read-only user

- The user's settings are `User.Settings`, one JSON column: add a property to `UserSettings` and it is stored, with no script; map an enum with `HasConversion<string>()` in `MortarDbContext`, so it is stored by name. A list in it is a nullable `ComplexCollection` that is replaced, not changed (`ViewCardLayouts`): the settings stored before it have none.
- What a setting does to every page goes on `<html>` as a `data-` attribute, written by `App.razor`, which is rendered once per page load: the menu that changes the main colour, the density or the season reloads the page.
- A colour a user picks is a value of the `Colour` enum, stored by name and never as a hex value. A new colour is a value of the enum with its `DisplayName`, and a line in each of `$colours` and `$colour-themes` in `Styles/custom.scss`; `npm run css` fails until the two agree.
- A title in a row has `row-title` (`wwwroot/app.css`): one line, cut, from `md` up and the whole of it on a narrow screen, where its row is `align-items-start md:align-items-center`. Do not put `text-truncate` on one. A box that grows with its text is a `textarea` with `grows`.
- A row of a list is a soft block in a `ul` of `item-rows`, as an item of a card is in its `card-items`, and a subtask is that block a step in. The classes are `RowLook`'s: take them from there, and do not write them out or use `list-group` for items.
- A new kind of row takes the density through one of the classes `wwwroot/app.css` names (`item-row`, `card-item`); do not give a density a rule of its own in a component's stylesheet.
- A read-only user, the demo's, is cascaded by `MainLayout`: `[CascadingParameter(Name = ReadOnlyUser.CascadeName)] private bool IsReadOnly { get; set; }`. A control that creates something is disabled for one, with `ReadOnlyUser.CannotAdd` as its title. A control that changes something stays as it is: the service refuses and `DemoRefusal` says so. A control the browser changes before the service answers draws itself again when the change was refused, as `DoneTick` does.
- What a viewer of a shared project cannot change is disabled or left out, not refused with a message, the star apart: ask the item's `CanChange`, the project's `CanEdit`.
- A new filter of the search goes in `SearchQuery`, the one place that writes a filter and reads it back, with `SearchQueryTests`, and in the hint of `Pages/Search.razor`. Full-text search, when it comes, replaces the query behind an interface; the page and the box stay.
- `Pages/About.razor` tells anybody what Mortar keeps, who sees it and how it is deleted: when the sign-in, the cookie, what is stored, sharing or deletion changes, change the page with it. `/theme` shows every colour for a user who chooses one, with what a developer calls a thing in brackets: keep both when adding to it, and look at it in both modes after a change to the colours.

## Bootstrap 6

Bootstrap 6 renames much of Bootstrap 5, and class names remembered from version 5 fail silently. Check a class against `wwwroot/css/mortar.css`, the stylesheet as it is compiled, or the documentation before using it: the index is https://getbootstrap.com/llms.txt, the pages are under https://getbootstrap.com/docs/6.0/, and the migration guide is https://getbootstrap.com/docs/6.0/guides/migration/.

| Bootstrap 5 | Bootstrap 6 |
|---|---|
| `btn btn-primary`, `btn-outline-primary` | `btn-solid theme-primary`, `btn-outline theme-primary`; also `btn-subtle`, `btn-text`, `btn-icon` |
| A colour per component (`alert-danger`, `badge bg-primary`) | The component with `theme-primary`, `theme-secondary`, `theme-danger` and so on |
| `d-md-none`, `col-md-6`, `p-lg-3` | A prefix: `md:d-none`, `md:col-6`, `lg:p-3` |
| `xxl` | `2xl`; the breakpoints are 1024px for `lg`, 1280px for `xl`, 1536px for `2xl` |
| `offcanvas` on a `div` | `drawer` on a `dialog`, with `data-bs-toggle="drawer"`; `lg:drawer` is inline from `lg` up |
| `modal` | `dialog` on a `dialog` element, with `dialog-header`, `dialog-body`, `dialog-footer` |
| `dropdown-menu`, `dropdown-item` | `menu`, `menu-item`, with `data-bs-toggle="menu"`; no wrapper and no `dropdown-toggle` |
| `form-check-input` | `check` on the input, inside `form-field` |
| `text-muted`, `text-body-secondary`, `bg-body-tertiary` | `fg-2`, `fg-3` and `bg-1`, `bg-2`, `bg-3` |
| `text-danger` | `fg-danger` |
| `fs-5` | `fs-xs` to `fs-6xl` |
| `--bs-body-bg`, `--bs-body-color` | `--bs-bg-body`, `--bs-fg-body`, with `--bs-bg-1` to `--bs-bg-3` and `--bs-fg-2`, `--bs-fg-3` |

- The spacing scale is not version 5's: `1` is 4px, `2` 6px, `3` 8px, `4` 12px, `5` 16px, `6` 20px, `7` 24px, `8` 28px, `9` 32px, and it continues past `9`. `p-3` is 8px, not 16px.
- `rounded-1` to `rounded-9` run from small to 1rem; `rounded-pill` and `rounded-circle` remain. Radius utilities have no responsive prefix.
- Light and dark: `wwwroot/theme.js` sets `data-bs-theme` on `<html>` before the page paints, and any element with `data-theme-toggle` switches it. Use the `--bs-*` variables in custom CSS, never a fixed colour, so both modes work, and check a new page in both.
- Colours: `Styles/custom.scss` is the one place with fixed colours, and says how they become ramps, themes and roles. Use a role for the interface (`theme-primary`, `theme-danger`) and a colour's own theme, through `Colour.ThemeClass()`, for something the user coloured, so a role can be given another colour without repainting anybody's projects. `theme-primary` follows the user's main colour.
- The stylesheet is compiled from Bootstrap's Sass, the `bootstrap` package of npm at the version in `src/Mortar.Web/package.json`, by `npm run css` (`Styles/build.mjs`). The result, `wwwroot/css/mortar.css` and `mortar.min.css`, is committed, so `dotnet build` and the deployment need no Node: compile after every change to `Styles` or to Bootstrap's version, leave the result with the change, and never edit the compiled files. `npm run css:check` writes nothing and fails when they are not what the sources give; `styles.yml` runs it.
- In Sass a custom property has no prefix (`var(--leaf-500)`); everywhere else it has one (`var(--bs-leaf-500)`).
- `custom.scss` takes Bootstrap part by part and leaves out the components Mortar has no use for: accordion, breadcrumb, carousel, nav-overflow, navbar, pagination, placeholder, popover, progress, stepper, toasts and tooltip. A component that is left out has no styles and nothing says so: add its `@use` line before using one.
- Bootstrap's script, `wwwroot/lib/bootstrap/js/bootstrap.bundle.min.js`, is copied from the package by `npm run css`; do not edit or replace it by hand. It is an ES module (`<script type="module">` in `App.razor`) and there is no `window.bootstrap` global. Components start from their `data-bs-*` attributes; import the module in a `.razor.js` file when a component must be driven from code.
- A `vstack` or `hstack` has `align-self: stretch`, so one with a fixed or a largest width sits at the start of its parent whatever the parent's `align-items` says: give it `align-self-center`.
- An inline `lg:drawer` lays its `drawer-body` out as a row with no padding; wrap its content in a column.
- `order-first md:order-0` moves an element to the front below `md`, and an empty `w-100 order-first md:d-none` block breaks the line after it. A control with no room in the top bar is `d-none md:d-inline-flex` there and `md:d-none` in the user's menu.

## Authentication

- The cookie carries Mortar's own user: `MortarPrincipal.Create` builds the claims, and the name identifier is `Users.Id`, never the provider's id. Read it with `GetUserId()`.
- A service takes the user id from the scoped `CurrentUser`, which is told who it works for once, at the edge, with `Set`: by `CurrentUserCircuitHandler` as a circuit opens and by the middleware `UseCurrentUser` for a request. With nobody told a service throws, and one scope works for one user: a job in the background makes a scope of its own and calls `Set`. Do not ask the `AuthenticationStateProvider` in a service, and do not set the user by hand in an endpoint.
- A user is found by provider and provider key only (`UserService.SignInAsync`), never by email address. Do not link accounts by email: not every provider verifies it. The same person signing in with Google and with Microsoft is two users; linking a second login is not built.
- Every page requires a signed-in user through `@attribute [Authorize]` in `Components/Pages/_Imports.razor`; a page for anonymous visitors adds `[AllowAnonymous]`.
- The inbox is `/inbox` (`AuthenticationExtensions.InboxPath`); a link to it is `href="inbox"`, never `href=""`. A return address is passed through `LocalUrlOrInbox`.
- The pages on `SignInLayout` (the welcome page, the about page, the error page) are static. A link to an `/auth` endpoint has `data-enhance-nav="false"`, so the browser follows the provider's redirect; signing out is a POST with an antiforgery token.
- A provider is added only when its `Authentication:{Google|Microsoft}:ClientId` and `ClientSecret` are both configured, and the welcome page shows a button for each one that is. The secret comes from Azure Key Vault, loaded when `KeyVault:Enabled` is true; with it false the app starts and only the development sign-in works, which exists in Development alone. A third provider is a package, a name, a case in `SchemeOf` and a button.
- Data Protection keys are stored in the `DataProtectionKeys` table through `MortarDbContext`, so the app needs its database to issue or read a cookie.

## Data access

- EF Core through `IDbContextFactory<MortarDbContext>`, one context per operation. A scoped `DbContext` lives as long as the circuit and goes stale.
- `await using var context = await contextFactory.CreateDbContextAsync(token);` stands alone, with a blank line before and after it.
- No repository or unit-of-work layer over EF Core. Business and data-access logic lives in services, registered through `AddMortarServices`. Do not copy a query into a second service; move it to the service that owns the entity and depend on that.
- SQL Server is the only supported database for now. Keep SQL Server-only features behind an interface, so a second provider stays possible; the locked reads are written in `MortarDbContext`, so no SQL text is in a service.
- Times are UTC in `datetime2(3)`; the context's convention converts every `DateTime`, so do not configure one per property.
- A new type goes where its needs put it. One that reads or writes the database, or needs the host, goes in `Mortar.Services`. One that needs neither and that a page or a test holds, a read model, the result of a change or a rule of text, goes in `Mortar.Core`, in the folder of its area. An internal helper that only a service uses stays beside that service. A type that is half and half is two types: `SearchQuery` reads the text of a search and `ItemQueries` applies it. A comment in `Mortar.Core` names a service as code (`<c>ItemService.SaveTextAsync</c>`), since a `cref` to a project it does not reference leads nowhere.
- A class's suffix says what it is for, not that it touches the database: `Service` for a class a page is given and that changes something, though it may read too; `Queries` for one a page is given that only reads and returns read models; a static helper that nobody is given has neither (`Access`, `UserData`, `ItemTextWriter`).

### The schema

- No EF Core migrations. A schema change is a new numbered script in `sql/` that the maintainer runs, with the matching change in `MortarDbContext`; say in the handoff which script a change needs. Never edit a script that has been committed, `001-initial.sql` included: making the scripts into one was the maintainer's decision, once, and is no pattern.
- `SchemaMappingTests` reads and writes every entity against a database built from the scripts: extend it with each new table or column.
- A new script is run by `UpgradeTests` with no change to them, against a database at version 1 that holds data: nothing that was there may be lost, the services must read what came out, and a second run must be refused. A script that converts or takes away something is named there and brings tests of its own; the summary of `UpgradeTests` says how. Never change `version-1-data.sql` to suit a script: it stands for rows that are there already.
- A table that hangs on a user without a cascade is added to `UserData`, which deletes an account's data in order, and to `AccountServiceTests`. A new required column is given a value in `DemoContent`.

### Who sees and changes what

- A service that reads or changes a user's data takes the user id from `CurrentUser` and starts every query from `Access`: `VisibleTo(userId)` for what the user may see, `EditableBy(userId)` for what the user may change, `OwnedBy(userId)` for what only the owner does. Do not write the rule of who sees or changes a project, an item or a label out again in a service. `OwnerId == userId` stands there only for what is the user's alone: a view, the user's own inbox, and what the owner does to a member or an invitation. A change to a row that is missing or not the user's to change does nothing.
- What a page is handed says the signed-in user's part outright and is no entity: `ProjectSummary.Role`, `ItemSummary.CanChange` and `CanDelete`, made by `Summaries`. Do not put the signed-in user's part back on an entity. A label and a view reach a page as their entities, which say nothing of the user. Extend `SharingTests` with every new query.
- An invitation's token is shown once and only its hash is stored: never store or log a token.
- A user can be read only, as the demo's is. A query asks `currentUser.GetId()`. A method that changes something starts with `if (currentUser.GetIdForWriting() is not { } userId) return;`, and one that says how it ended returns `ChangeOutcome.ReadOnly` there; a method that returns what it creates asks `GetIdForCreating()`, which throws for one. Every new public method of a service that is not a query (its name does not start with `Get`) needs a call in `ReadOnlyUserTests`, and a new service that changes something joins the list of services there; a test fails until both are so.

### Changing an item

- A change of `ItemService` and of `ItemPlacementService` says how it ended: a `ChangeOutcome` for one item, an `ItemsChangeResult` for several. A change that would change nothing is not written, says nothing to `ChangeNotifier` and leaves `UpdatedAt` alone.
- An item says when it was done and when it was archived, `Item.DoneAt` and `Item.ArchivedAt`, each null while it is not so; there is no yes-or-no column. Each is written as one statement over the items that are not so yet (`ExecuteUpdateAsync`): do not load an item to tick or to archive it.
- An item is deleted for good by its owner alone; an editor archives it.
- A subtask is an item with a parent (`Item.ParentId`), one level deep, and has no place of its own: the database's key holds it to a parent of the same owner that is no subtask, and `Access` lets whoever sees or changes the parent see or change it. It is ticked and renamed through `ItemService` as an item is, and added, moved and deleted through `SubtaskService`, which alone writes `ParentId` and `Position`; a move writes the moved item's row first, while it has the version that was read, and `SubtaskMoveTests` has the changes that meet. A query that lists or counts items, or a change that is for an item alone, starts from `OfTheirOwn()`, and a read model carries the subtasks with their item (`ItemSummary.Subtasks`). The database does not cascade from a parent: code that deletes items deletes their subtasks first.
- Where an item is, is a row of `ItemProjects` (`Item.Placements`), and a label on it a row of `ItemProjectLabels`; the database's keys keep an item in its owner's projects and a label in its project. Write a place, or a label on one, through `ItemPlacementService` and `ItemPlaces` only, and read them through `Access.WithPlacesFor(userId)`. The inbox rule lives in one place, `ItemPlaces.KeepInboxRule`. A name and a title are trimmed and checked by `RequiredText.Trim`.
- `Items.Version` is a SQL `rowversion`, mapped as a value the database generates and not as EF Core's concurrency token: a tick, a label or a move must not be refused because the row changed meanwhile. Do not put `IsRowVersion()` or `IsConcurrencyToken()` on it. Only a write that depends on what it read names the version in its own `WHERE` and reads again when no row matched (`ItemTextWriter`, `ItemPlacementService`). `CardArrangements.Version` is the other case and has `IsRowVersion()`.
- Two changes of an item's places or labels that meet are both made, and nothing is refused with a question. Whoever adds an item to a project first reads the project's row with `MortarDbContext.LockedProject`, inside a transaction, as the project's deletion does. Each safeguard has a test in `ItemPlacementTests` that fails without it: a new change of places or labels brings one too.

### Tests

- Tests run against LocalDB in a database of their own, built from the scripts, never against the development database. Each test creates its own user, so tests sharing a database do not see each other's rows: a test starts with `await using var services = await database.SignInNewUserAsync(token);`. `DatabaseFixture` says what else it gives: a member, a read-only user, a clock, nobody signed in.
- A test of two changes at the same moment does not start two tasks, which can pass without meeting. It gives the services a `BeforeCommand`, which runs the second change just before the first one's write is sent (`ItemTextTests`); a second change that has to wait for a lock is started there, and the test goes on once `database.WaitUntilBlockedAsync` sees it wait (`ItemPlacementTests`).
- What needs no database is tested without one, in `Core`: the rules of text, where the cards go, what a page does with a change. A type's tests are named after it (`BoardTests`, `ChangeRelayTests`).

## Notes and work queue

- [notes/now.md](../notes/now.md) is the single queue: what waits on the maintainer, the roadmap, and what is done, a line each. [notes/decisions.md](../notes/decisions.md) holds what is decided and cannot be read from the code: what is agreed for work that is not built, why a choice is as it is, what was decided against, and the known gaps. Read it before proposing a change of direction.
- After work that changes implementation, behaviour, architecture or a decision, update `notes/now.md` in the same change, and the plan or `notes/decisions.md` where the work changes them. Record what remains and the validation actually performed.
- A piece of work that needs deciding first gets a plan in `notes/plans/`, settled before building. When its work lands, move what stays true beside the code or into this file, put what is decided and still not built in `notes/decisions.md`, and delete the plan. The notes do not keep the story of finished work: that is in the commits.
- Keep proposed ideas, built code and the maintainer's acceptance distinct. Do not mark work done that was not verified, and do not copy secrets into the notes.

## Commit messages

Visual Studio's commit message generator reads this file and not `.github/git-commit-instructions.md`, so the rules are here in short. That file is the full version, with the type table, the scopes and examples, and it wins where the two differ.

```text
<type>[(scope)][!]: <description>                   several files changed
<type>[(scope)][!]: FileName.ext - <description>    one file changed

- body bullets, optional
```

- The type is one of `feat`, `fix`, `refactor`, `perf`, `docs`, `test`, `build`, `ci`, `style`, `chore`, `revert`. The scope is optional and lowercase, the changed area: `fix(auth): ...`. `!` before the colon marks a breaking change.
- One file changed: its name stands before the description, then ` - `. Several files changed: no file name in the subject.
- The description is imperative ("Add", not "Added"), starts with a capital letter and has no full stop; pull request titles take the same form. The whole subject line is 72 characters or fewer; aim for about 50.
- Spelling is British ("normalise", "colour"); identifiers and file names keep their own.
- The body follows one blank line and is bullet points starting with `- `, never paragraphs; leave it out for a small change. With several files, one bullet per file, `- FileName.ext: What changed`; above about ten files, group by area.
- No trailers nobody asked for (`Signed-off-by`, `Co-authored-by`). For the commit box, output the message alone, with no code fence and no introduction.

```text
feat(data): ItemService.cs - Add FetchInboxAsync

- Return the items that belong to no project, newest first
- Leave archived items out
```

## Formatting rules for edits

- **Keep the file's line endings.** Files are CRLF in the working copy (the index holds LF; `core.autocrlf` converts). Never convert a file to LF and never mix the two. A tool that writes LF (a heredoc, a script, a whole-file rewrite) must be followed by normalising the file back to CRLF; check with `git ls-files --eol <path>`, which should read `w/crlf`.
- **Files end on their last character, with no trailing newline.** An editor that shows an empty last line is showing a newline that should not be there. A tool that appends a final newline must be followed by trimming it.
- After an edit, check the touched region for a doubled blank line; the file should read as if the removed text had never been there.
- Trailing whitespace is trimmed (`.editorconfig`); do not introduce any.
- When moving or copying code, preserve its blank lines.
- Do not create line-ending-only or whitespace-only diffs.

## Maintenance

> [!IMPORTANT]
> Keep this document short and accurate: every session reads all of it.

- A rule that a session must know before it opens a file goes here: a convention, a "do not", a trap the build does not catch. Give it a line, and name the type to open.
- How a part works, and why it is built so, goes beside the code: in the summary of the type that owns it or the comment that opens the component. A new component, service or rule of text is described there, not here; add it to [Where to look](#where-to-look) only when it starts an area or is where an area's work begins.
- When a planned part is built, rewrite what this file says of it to describe what exists; remove guidance that no longer applies.