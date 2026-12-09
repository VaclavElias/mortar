# Copilot for Mortar

These repository instructions guide GitHub Copilot, Claude and similar AI assistants working on Mortar. `CLAUDE.md` and `AGENTS.md` point here; this file is the single source.

> [!NOTE]
> Mortar is at the very start. Breaking changes are acceptable when they move the project forward; call them out clearly.

## Project overview

Mortar is an open-source app for managing personal, work, home or any other projects in one place. An item lives once and can belong to several projects, the way a Gmail message carries several labels. It has a Gmail-style list with an inbox, labels, and a masonry card view. Projects can later be linked to GitHub Issues or Azure DevOps, and shared with other users.

- **Runtime:** .NET 11, nullable reference types and implicit usings enabled.
- **UI:** Blazor Web App with interactive server rendering, Bootstrap 6 (alpha); see [Bootstrap 6](#bootstrap-6).
- **Data:** EF Core on SQL Server only for now: LocalDB in development and tests, Azure SQL when hosted. The schema is hand-written SQL scripts under `sql/`, not EF Core migrations. The schema, the model, `UserService`, `UserSettingsService`, `ItemService`, `ProjectService`, `LabelService` and `ViewService` exist.
- **Authentication:** cookie authentication with Google and Microsoft (personal accounts) as the external providers; no ASP.NET Core Identity. See [Authentication](#authentication).
- **Hosting (planned):** not decided; the maintainer's to research.

"Planned" means decided and not built. The decisions and the open questions are in [notes/plans/foundation.md](../notes/plans/foundation.md). Do not write code that assumes a planned part exists; check the tree first.

## Repository structure

- `src/Mortar.Web`: the Blazor Web App. `Program.cs` is the composition root; `Authentication` holds the cookie and Google set-up and the `/auth` endpoints, `Configuration` the Key Vault loading, `AppOptions` and `DemoBuilder`; `Components/Layout` holds the shell (`MainLayout`, `NavMenu`, `AppFooter`) and `SignInLayout`, `Components/Pages` the routable pages, `Components/Shared` the reusable components (`Icon`, `UserMenu`, `ItemList`, `ItemListBar`, `ItemDialog`, `NewItemDialog`, `LabelBar`, `LabelBadge`, `PageHeader`, `ProjectHeader`, `ViewTabs`, `NameBox`, `ConfirmDelete`, `ProjectMenu`, `ColourPicker`, `CardOptions`, `CardGrid`, `BreakpointWatcher`, `CardDrag`, `SeasonArt`, `DemoBar`, `DemoRefusal`, `Loading`, `NotesHint`) and their base class `CancellableComponent`, with `LabelDrag`, the scoped state of a label dragged from the sidebar, and `SearchAddress`, the search page's address, `Components/Seasons` a season's artwork and `Seasons` its option, `wwwroot` the static assets, with Bootstrap under `wwwroot/lib/bootstrap`.
- `src/Mortar.Services`: the business and data-access services (`UserService`, `UserSettingsService`, `ItemService`, `ProjectService`, `LabelService`, `ViewService`, `SharingService` and `DemoService` so far), `MarkdownRenderer`, `ItemMarkdown`, `OpenCounts`, `CurrentUser`, `MortarPrincipal` and `Access`, which says who sees and who changes what, registered by `AddMortarServices`.
- `src/Mortar.Infrastructure`: `MortarDbContext`, which maps the schema, and, later, the clients for external systems.
- `src/Mortar.Domain`: the entities (`User` with its `UserSettings`, `UserLogin`, `Project` with its `ProjectMember`s and `ProjectInvitation`s, `Label`, `Item` with its `ItemStar`s, `View`) and enums (`Colour`, `CardLabelDisplay`, `CardLayout`, `ProjectRole`); references nothing and stays free of EF Core.
- `sql/`: the schema as numbered, hand-written scripts (`001-initial.sql`, `002-views-colours-settings.sql`, `003-label-colours.sql`, `004-project-positions.sql`, `005-sharing.sql`, `006-invitations.sql`, `007-item-stars.sql`); each ends by recording its number in `SchemaVersions`.
- `tests/Mortar.Tests`: xUnit v3 on Microsoft Testing Platform (`global.json` selects it), with AwesomeAssertions. `Database/DatabaseFixture` builds a LocalDB database from `sql/` for a test class and drops it afterwards.
- `notes/`: working documents for the maintainer and AI sessions. [notes/now.md](../notes/now.md) is the page to open first; `notes/plans/` holds one document per piece of planned work, [m1-items.md](../notes/plans/m1-items.md) holding what M1 left open; [welcome-and-demo.md](../notes/plans/welcome-and-demo.md) what the welcome page and the demo left open; [m6-sharing.md](../notes/plans/m6-sharing.md) the decisions and the steps of sharing.
- `.github/`: this file and [git-commit-instructions.md](git-commit-instructions.md), the full commit message rules.
- `Mortar.slnx`: the solution. `Mortar.ndproj` is its NDepend project; the results go to `NDependOut/`, which is ignored. An issue that is accepted is suppressed in `src/Mortar.Web/GlobalSuppression.cs`, for every project, with its reason (`SuppressMessage("NDepend", "ND1804:...", Target = "Assembly:Namespace.Type", Scope = "deep")`); `Mortar.Web.csproj` defines `CODE_ANALYSIS` so the attributes are compiled in. ND2001 is off: it disagrees with the `_camelCase` of static fields. One issue is reported and left as it is, by the maintainer's decision: ND1407 on the assembly `Mortar.Domain`, a metric that a small domain project with no dependencies cannot meet. An issue check that reports that one alone is clean; do not add interfaces or references to the domain to satisfy it.

References run one way: `Mortar.Web` to `Mortar.Services` to `Mortar.Infrastructure` to `Mortar.Domain`. Do not add a reference in the other direction.

The target framework, nullable and implicit usings are set once, in the root `Directory.Build.props`, so a project file that lacks them is not missing anything. MSBuild reads only the nearest `Directory.Build.props`: `tests/Directory.Build.props` imports the root one, and any new nested file must do the same.

## Build, run and test

```bash
dotnet build Mortar.slnx
dotnet run --project src/Mortar.Web          # https://localhost:7291
dotnet test --project tests/Mortar.Tests/Mortar.Tests.csproj
```

Validate a change with a build that has no warnings and the tests, and say so when a change was not run in the browser. `dotnet test` needs `--project`, and filters are xUnit's (`--filter-class`, `--filter-method`). Check the test count, not only the exit code: a filter that matches nothing still passes. The database tests use `(localdb)\MSSQLLocalDB`; set the environment variable `MORTAR_TEST_SQL_SERVER` to run them against another server, such as the instance's named pipe (`np:\\.\pipe\LOCALDB#...\tsql\query`) when a session cannot reach LocalDB by its name.

## Working norms

- **Leave finished work uncommitted.** The maintainer reviews file by file and commits what is approved. Never commit, push or open a pull request.
- Read [notes/now.md](../notes/now.md) and the plan it links before substantive work, and update both afterwards (see [Notes and work queue](#notes-and-work-queue)). The user's current request takes precedence over the queue.
- Inspect the existing implementation before proposing changes; do not invent APIs or patterns that are not in the repository.
- Keep changes focused. List nearby cleanup ideas as suggestions with a reason and an effort; apply them only after confirmation. Flag an obvious bug, a missing disposal or an async mistake with its severity.
- Reuse existing services, extensions and components. Search for one before adding a helper, a wrapper, a base class or a package.
- Do not introduce an unrelated framework or a large library (a component suite, a mediator, a repository layer) unless asked.
- Use descriptive, real-word identifier names. Single-letter names are for short-lived loop indices only.
- **Raise the version with the work.** `App:Version` in `src/Mortar.Web/appsettings.json` has four numbers, `0.1.0.0`, and the footer shows it. The first is the maintainer's. Raise one of the other three once for each piece of work left for review, not for each edit: the last for a fix or a small change, the third for a new feature or a step of a plan, the second when a milestone is finished; the numbers to the right of the one raised go back to 0. A change to the notes or the instructions alone raises nothing. Say the new version in the handoff.
- Never put a secret in `appsettings*.json`. Local secrets go in user secrets; a client ID and a callback path are public and can stay in configuration.

## Coding style and conventions

`.editorconfig` sets only the spelling languages, the encoding, the line endings and the whitespace; everything else is the Visual Studio default. The style rules below are not enforced by tooling, so follow them by hand.

- `Mortar.Services`, `Mortar.Web` and `Mortar.Tests` each have a `GlobalUsings.cs` for the namespaces nearly every file needs (`Mortar.Domain`, `Mortar.Services`, EF Core, the components namespace). Do not repeat those in a file; add a namespace there only when most files of the project use it.
- Use the latest C# features where they improve clarity: file-scoped namespaces, target-typed `new`, pattern matching, collection expressions, raw string literals, `required`/`init`, the `field` keyword, primary constructors where they reduce boilerplate.
- Use `var` when the type is obvious from the right-hand side or it improves readability.
- Keep nullable-reference warnings at zero. Avoid the null-forgiving operator (`!`) unless the invariant is obvious or documented.
- One public type per file. Avoid `#region`. Partial classes are for Blazor `.razor.cs` code-behind and generated code only.
- Private and internal fields are `_camelCase`, a `static readonly` one included (`_pipeline`); constants are `PascalCase`.
- XML documentation comments are optional, but every XML comment block has a `<summary>`.
- Comments describe the code as it is now. The story of a change goes in the commit message. When a reason is not obvious from the code, give it in one or two lines.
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

- Blazor-first: no MVC or Razor Pages. Minimal API endpoints are for what a component cannot do, such as the sign-in and sign-out endpoints that set and clear the cookie.
- Pages declare their route with `@page` and live in `Components/Pages`; layouts live in `Components/Layout`.
- Keep pages and components thin: they orchestrate services and do not query the database.
- A simple component stays in one `.razor` file; a complex one uses `.razor` with a `.razor.cs` code-behind. A code-behind class takes its services through a primary constructor (`public partial class Cards(ProjectService projectService, ItemService itemService) : CancellableComponent`), not `[Inject]` properties.
- A component that calls a service inherits `CancellableComponent` (`public partial class ViewTabs(ViewService viewService) : CancellableComponent`, with `@inherits CancellableComponent` in the `.razor` file, or the two halves disagree about the base class) and passes `DisposalToken` to every call. Do not give a component a `CancellationTokenSource` of its own. One that listens to a service's `Changed` overrides `Dispose(bool)`, stops listening and calls the base; one that is `IAsyncDisposable` calls `Dispose()` from `DisposeAsync`, since Blazor calls only the latter. The base class is for cancellation only: do not add loading flags, titles or logging to it.
- **Bootstrap 6 classes first.** Style with Bootstrap's components and utilities; write a class of Mortar's own only where Bootstrap has none (a fixed size of the shell, a sticky offset), and say in a comment why. Prefer setting a component's `--bs-*` variable over overriding its rules. What remains goes in the component's `.razor.css`; `wwwroot/app.css` is for the few global rules and `wwwroot/palette.css` for the colours.
- Keep JavaScript interop minimal; a collocated `.razor.js` module when it is needed. `ItemDialog.razor.js` opens the browser's modal dialog, for `ItemDialog` and `NewItemDialog` alike, and takes the focus off the title that opened it when it closes; `BreakpointWatcher.razor.js` reports the window's breakpoint. Put a JS interop call in a `try` that catches `JSDisconnectedException`; the build warns otherwise (BL0016).
- For communication across components prefer a scoped state service over a chain of cascading `EventCallback`s. `ProjectService.Changed` and `ViewService.Changed` are the examples: the sidebar, the project page and the cards page each reload when another of them changes a project or a view, and go through `InvokeAsync` to do it. A page whose project or view was deleted elsewhere leaves by itself from that handler.
- Every page starts with `<PageHeader Title="..." />`, with its buttons or tabs as child content. The row is as tall as a button whether it has one or not, so the content below does not move from page to page; do not write an `h1` of a page's own. A top row that does more than show buttons is a component around `PageHeader`: `ProjectHeader` renames and deletes a project, `ViewTabs` is the cards page's row with its views. Each changes things through its service and keeps only its own open-box state; the page hears the service's `Changed` and hands over the new data, and gives the component a key (`@key="@($"header-{_project.Id}")"`) so an open box does not follow to another project or view.
- Where content is still being loaded, a component shows `<Loading />`, a spinner in the place of the empty state that comes into sight only after a moment, so a quick load shows none. `ItemList` holds it for every page that lists items; a page that must load something before it can draw its header shows an empty `<PageHeader />` above it (`Pages/ProjectItems.razor`, `Pages/Members.razor`). Do not write a spinner out again, and do not leave a page blank while it loads. A page that is reused from one address to the next says that something is missing only from what it loaded for the address it shows (`Cards.IsViewMissing` compares `_loadedViewId` with `ViewId`): until then the old state belongs to the address before.
- Keys of sibling components must differ even between different components: two siblings keyed with the same number throw when the page renders, which the build does not catch. Give a key a prefix when a sibling is keyed by an id too.
- A delete is asked about first with `ConfirmDelete`, the question as its child content, `IsSmall` in a row, `ConfirmText` where the word is not "Delete" ("Leave", "Take out"); a label's badge is `LabelBadge`. Do not write either out again.
- A sidebar row that has actions is a `nav-row`: the `NavLink`, then a `nav-row-more` button with its menu, shown on hover, on focus and always on a touch screen (`NavMenu.razor.css`). Rename and delete happen in the row, with `NameBox` and `ConfirmDelete`. A section's add button sits beside its heading and opens a `NameBox` as the first row. A project's menu is `ProjectMenu`, on its page and in the sidebar alike. The inbox, Starred, a project and a label name show their open items, those neither done nor archived, as a `nav-count` at the end of the link (`ItemService.GetOpenCountsAsync`, which returns `OpenCounts`); in a `nav-row` it gives way to the menu button. They are counted when the sidebar loads, when a project, a view or a label changes and when an item is captured (`ItemService.Captured`), not when an item that exists changes: `ItemService` has no `Changed` yet.
- The footer line is `AppFooter`, in the shell's footer and on the welcome page: the year, `App:Version` from configuration (`AppOptions`), the environment and the runtime. A season's artwork keeps clear of the middle of the strip, where the line is.
- A page that lists items passes a query of `ItemService` to the `ItemList` component (`<ItemList Load="ItemService.GetInboxAsync" />`) and gives it the empty state; the row and its actions live in `ItemList` only. A project's page also passes `ProjectId`, so the quick-add box captures into that project. A row has a square box that selects it and a round one (`check rounded-circle`) that marks it done; the bar above the list, `ItemListBar`, acts on the selected rows through the `ItemService` methods that take several ids. `ItemList` owns the set of selected ids and hands it to the bar. The bar's "Copy" puts the selected rows on the clipboard as a Markdown task list (`ItemMarkdown.ToList`: a box per title, ticked when the item is done, the body indented under it), by calling the browser's `navigator.clipboard.writeText` by name, with no script file. A row and the bar have `ps-3`, so the boxes stand a little in from the edge. The labels that can go on an item, grouped by project with their headings, come from `LabelGroups.Of`, for the row's menu and the dialog alike.
- "New item" in the sidebar opens `NewItemDialog`: a title and one place for it, the inbox or a project, the project whose page is shown being chosen already. `NavMenu` only raises `OnNewItem`; `MainLayout` renders the dialog, outside the drawer, and the button has `data-closes-drawer`, which `sidebar.js` closes the drawer for as it does for a link. The button is disabled for a read-only user, so the dialog holds no `DemoRefusal`.
- A captured item reaches the pages through `ItemService.Captured`, raised by both `CaptureAsync`: `ItemList`, `Cards` and `NavMenu` hear it and load again, so the code that captures, a list's add box included, does not reload by itself. A change to an item that exists raises nothing: whoever makes it reloads what it shows.
- An item is opened in `ItemDialog`, from its title in a list or on a card: whoever shows it sets an item id, renders `<ItemDialog ItemId="..." OnClosed="..." />` and reloads when it closes. It is a native `<dialog class="dialog">` opened with `showModal()`; Bootstrap's styles follow the `open` attribute, so its script is not involved. A choice inside it is a `chip` with a tick, not a menu.
- An item that has notes says so with `NotesHint`, which takes the body and adds no column: in a list's row the first line of the notes in grey inside the title's button (`IsSnippet`), cut before the title is, and on a card and below `md` a small icon after the title, a sibling of it so a long title does not cut it off, with that line as its tooltip. The line is `MarkdownRenderer.ToFirstLine`: plain text with the marks of Markdown taken off, written as a title is and never as markup.
- An item's body is Markdown and reaches a page only through `MarkdownRenderer.ToHtml`, which shows HTML in the source as text and empties a link that is not `http`, `https`, `mailto` or on this site. Never put a body on a page as a `MarkupString` any other way.
- Every list of items has the open ones first and the done ones below, each group newest first; `ItemService.ListAsync` and `ProjectService.GetBoardAsync` sort them. Ticking an item changes it in place without a reload, so it moves down only when the list is next loaded.
- The inbox rule lives in one place, `ItemService.ChangeProjectsAsync`: an item in any other project is not in the inbox, and an item in no project is. Change an item's projects through `AddToProjectAsync`, `RemoveFromProjectAsync` and `MoveToProjectAsync` only.
- A label belongs to one project, the inbox included, and goes only on an item of that project: `ItemService.SetLabelAsync` checks it, and `ChangeProjectsAsync` takes a project's labels off an item that leaves the project. A page that passes `CanFilter` to `ItemList` gets the `LabelBar` above the list: the labels of its project as chips that filter the loaded items in memory and can be dragged onto a row to label it, and the box that edits them. A chip is a `span` with `role="button"`, because Firefox does not start a drag from a `button`, and has `transform: translate(0, 0)`, so Chromium draws the dragged chip without the page behind its round ends. `LabelService.Changed` reloads the list and the sidebar. The sidebar lists each label name once (`LabelService.GetNamesAsync`), its icon in the colour the labels of that name share, plain when they differ; `/labels/{name}` gathers the items of every label of that name, and takes the rest of the address as the name so a slash in one works.
- Drag and drop uses the browser's own events, with no script: the source has `draggable="true"` and `@ondragstart` remembers what is dragged in a field of the component; the target has `ondragover="event.preventDefault();"` as a plain attribute and `@ondrop`. `Pages/Cards.razor` is the example. It does not work on touch screens, so every drag has a menu that does the same. What follows the pointer is drawn by the browser from the element as it is when the drag starts, so style it with `:active` (`Pages/Cards.razor.css`), not with a class set from an event.
- A label in the sidebar can be dragged onto an item, in a list's row or on a card, and means the label of that name in the item's project. `LabelDrag`, a scoped service, holds the name between the sidebar, which starts the drag, and the page, which takes the drop. `ItemService.AddLabelByNameAsync` puts the label on: it makes one in the project when the project has none of that name, in the colour the labels of that name share or else Slate, and does nothing when the item has it already. On a card the project is the card's; in a list it is the page's, or the item's own projects on a page that has none. What is dragged is a link, so a target has `@ondrop:preventDefault="true"`, or Firefox opens it. A page hears `LabelDrag.Ended` to reload and to take the highlight off.
- The cards are in the user's order: `Project.Position`, lowest first, the inbox with 0 and always first; a new project goes last, and the sidebar and the menus keep listing projects by name (`GetProjectsAsync`). `ProjectService.MoveAsync(projectId, targetProjectId)` gives a project the place another one has and numbers the user's projects again. On the cards page a card is dragged by its header onto another card, and its "Move earlier" and "Move later" menu does the same past the cards that are shown, which in a view are the view's. `CardDrag`, a plain class the page holds, remembers whether an item or a card is dragged and which card it is over; `Cards.DropAsync` asks it. The name in a draggable header has `draggable="false"`, or the browser drags the link alone. `Cards` is near NDepend's limits of 20 methods and 15 fields (18 and 14): give it a component or a class like `CardDrag`, not more members.
- A colour a user picks is a value of the `Colour` enum, one of the palette's eight names, stored by name and never as a hex value. `ThemeClass()` gives the class that paints it and `DisplayName()` the name a person reads; `ColourPicker` is the row of swatches. A project's colour tints its card's header (`Pages/Cards.razor.css`); a label's colour paints its badge and its chip, and is never null.
- A view is a named set of projects for the cards page (`/cards/{viewId}`); with no view the page shows every project, and the inbox is in every view. `ProjectService.GetBoardAsync` takes the view. The page remembers the view it shows (`UserSettings.CardsViewId`): coming to `/cards` from another page opens that view again, while `/cards` reached from a view, which is the "All" tab, is a choice and is remembered as one. The two menus at the end of its top row are `CardOptions`: how many cards go side by side (`CardLayout`; the first is hidden below `md`, where every layout is one card across) and how a card shows labels. The page binds to both.
- The cards are set out by `CardGrid`, in columns that are dealt in code and not by CSS, so a short card has the next one straight under it and the cards still read across: `CardColumns` holds how many go side by side in each layout at each breakpoint (the default is 1, 2, 2, 3, 4 from narrow to `2xl`) and deals them, the seventh under the first. Only the browser knows the window's width, so `BreakpointWatcher` reports the breakpoint (`ScreenBreakpoint`) after the first render and when the window crosses one; until then `CardGrid` gives every card a column of its own with the grid classes of the same table, so the number side by side does not jump. Give a card a key with a prefix (`card-{id}`). Use `BreakpointWatcher` only where code must know the width; what classes can do, classes do.
- The user's settings are `User.Settings`, one JSON column: add a property to `UserSettings` and it is stored, with no script; map an enum with `HasConversion<string>()` in `MortarDbContext`, so it is stored by name. `CardLabels` (`CardLabelDisplay`) is how the cards page shows labels: hidden, names under the title, names beside it, or coloured dots; `CardLayout` and `CardsViewId` are that page's too. `UserSettingsService` reads and changes them. The main colour goes on `<html>` as `data-primary`, written by `App.razor`, which is rendered once per page load; the user menu reloads the page after changing it.
- A read-only user, the demo's, is known to the shell: `MainLayout` cascades it, and a component takes it with `[CascadingParameter(Name = ReadOnlyUser.CascadeName)] private bool IsReadOnly { get; set; }`. A control that creates something is disabled for one, with `ReadOnlyUser.CannotAdd` as its title (`NameBox` has `IsDisabled` and `DisabledTitle`). A control that changes something stays as it is: the service refuses, and `DemoRefusal` shows the message, in the shell through `DemoBar` and inside `ItemDialog`, since a modal dialog covers everything outside it; a new modal dialog that changes things holds a `<DemoRefusal />` too. A component that draws a change before the service answers (a done tick) checks `IsReadOnly` first and draws the control again, with a key that counts the refusals (`_refusedTicks`): Blazor does not untick a box whose value it believes unchanged.
- Search is the box in the top bar, a form in `MainLayout` that goes to `/search?q=...` on Enter; `SearchAddress` writes that address and reads the text back, so the box shows what the page shows and is empty elsewhere. Emptying the box with its cross or with Esc ends the search: back to the page it started from, or to the inbox when the search page was opened first. The browser says so with its `search` event, which Blazor has no handler for, so the input resets the form by name (`onsearch="if (!this.value) this.form.reset();"`) and the form's `@onreset` does the rest; Chromium and Safari have the event, Firefox does not. `Pages/Search.razor` hands `ItemService.GetMatchingAsync` to `ItemList`: every word of the text must be in an item's title or its body, the archived items are found too, and a wildcard is taken as it is written (`LIKE` with the wildcards escaped; at most eight words). Full-text search, when it comes, replaces that query behind an interface (see [Data access](#data-access)); the page and the box stay.
- Icons are drawn by the `Icon` component from the `IconName` enum; add a shape there before reaching for an icon library. A choice of how something is shown can have an icon that draws it, as the four of the cards' "Labels" menu do (`IconName.LabelsBelow` and its siblings: a line for the title, a pill for a name, a dot for a colour).
- Seasons: `Season:Current` in configuration (`None` or `Autumn`) is the season; there is no calendar yet. `App.razor` puts `data-season="autumn"` on `<html>` and links `wwwroot/seasons/autumn.css` only while it is on. A layout places `<SeasonArt Placement="..." />` (`Backdrop` behind the welcome page, `Footer` in the shell) and never checks which season it is; `SeasonArt` picks the component from `Components/Seasons`. Artwork is inline SVG, decorative (`aria-hidden`, `pe-none`), coloured in the season's stylesheet from the `palette.css` ramps with `light-dark()`, so it follows both modes. Movement is CSS only, inside `@media (prefers-reduced-motion: no-preference)`, and only behind a page: the shell's footer strip stays still. A leaf on the ground roams half the page's width towards the middle (`--autumn-way`, set by `AutumnLeaf`) and back, in 60 to 85 seconds each way. `Season:DriftingLeaves` (`SeasonOptions`) is how many leaves `AutumnWind` carries across the backdrop. A new season is an enum value, its components, a case in `SeasonArt` and `seasons/{name}.css`.

## Bootstrap 6

Bootstrap 6 renames much of Bootstrap 5, and class names remembered from version 5 fail silently. Check a class against `wwwroot/lib/bootstrap/css/bootstrap.css` or the documentation before using it: the index is https://getbootstrap.com/llms.txt, the pages are under https://getbootstrap.com/docs/6.0/, and the migration guide is https://getbootstrap.com/docs/6.0/guides/migration/.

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
- Light and dark: `wwwroot/theme.js` sets `data-bs-theme` on `<html>` before the page paints, from the choice in local storage or else the system setting, and any element with `data-theme-toggle` switches it. Use the `--bs-*` variables in custom CSS, never a fixed colour, so both modes work, and check a new page in both.
- Colours: `wwwroot/palette.css`, loaded after Bootstrap, is the one place with fixed colours. It defines a ramp (`--bs-leaf-025` to `--bs-leaf-975`, mixed the way Bootstrap mixes its own) for each of Mortar's eight colours and points the roles at them: primary is `leaf` (orange), accent `canopy` (lime), success `park`, danger `ivy`, warning `plane`, info `sky`. Secondary and inverse stay Bootstrap's greys. `theme-slate`, `theme-brick` and `theme-leaf` are Mortar's extra themes; they have a theme class only, no `bg-`, `fg-` or `border-` utilities. `theme-leaf` is always orange, while `theme-primary` follows the user's main colour: `[data-primary=sky]` and its siblings point the primary role at another colour's role. Use `theme-primary` for the interface and a colour's own theme for something the user coloured.
- Bootstrap is used as shipped, not compiled from its Sass: the sources write variables without the `--bs-` prefix and need a PostCSS step (`postcss-prefix-custom-properties`) that the scripts and `--bs-*` names depend on. Customise through `palette.css` and the `--bs-*` variables.
- The script is an ES module (`<script type="module">` in `App.razor`) and there is no `window.bootstrap` global. Components start from their `data-bs-*` attributes; import the module in a `.razor.js` file when a component must be driven from code.
- A `vstack` or `hstack` has `align-self: stretch`, so one with a fixed or a largest width sits at the start of its parent whatever the parent's `align-items` says: give it `align-self-center` (`Welcome.razor`).
- An inline `lg:drawer` lays its `drawer-body` out as a row with no padding; `NavMenu` wraps its content in a column for that reason.
- Below `lg` the sidebar is a drawer, and `wwwroot/sidebar.js` closes it when a link in it is followed, by pressing the drawer's own close button: Blazor changes the page without loading it again, so the drawer would stay open. Do not put `data-bs-dismiss` on a link: Bootstrap cancels the click of a link that has it, and Blazor then does not navigate.
- A narrow screen gets another arrangement from the responsive classes, not from a second copy of the markup: `order-first md:order-0` moves an element to the front below `md`, and an empty `w-100 order-first md:d-none` block breaks the line after it (`ItemDialog`'s header: the title and the close button, then the tick, the star and the archive button). A control with no room in the top bar is `d-none md:d-inline-flex` there and `md:d-none` in the user's menu, as the light and dark switch is.

## Authentication

- The cookie carries Mortar's own user: `MortarPrincipal.Create` builds the claims, and the name identifier is `Users.Id`, never the provider's id. Read it with `GetUserId()`; a service takes the user id from the scoped `CurrentUser`.
- A user is found by provider and provider key only (`UserService.SignInAsync`), never by email address. Do not link accounts by email: not every provider verifies it.
- The first sign-in creates the user, the login and the inbox with its default labels in one save.
- Every page requires a signed-in user through `@attribute [Authorize]` in `Components/Pages/_Imports.razor`; a page for anonymous visitors adds `[AllowAnonymous]`.
- The welcome page, `Welcome.razor`, answers at `/` and at `/sign-in`, where a visitor who is not signed in is sent with a return address and where a failed sign-in says so. It is on `SignInLayout` and sends a signed-in user on to the return address or the inbox. The inbox is `/inbox` (`AuthenticationExtensions.InboxPath`); a link to it is `href="inbox"`, never `href=""`.
- The welcome page is static (`[ExcludeFromInteractiveRouting]`), and a link to an `/auth` endpoint carries `data-enhance-nav="false"`: Blazor's enhanced navigation cannot follow the redirect to Google and drops the theme attribute from `<html>`.
- `/auth/sign-in?provider=...` challenges Google or Microsoft (`AuthenticationExtensions.GoogleProvider`, `MicrosoftProvider`; Google without a name), `/auth/sign-out` is a POST with an antiforgery token, and `/auth/dev-sign-in` exists in Development only and signs in a fixed local user. `/auth/demo` exists only while `Demo:Enabled` is true and signs the visitor in as the demo's user, read only, with a cookie that ends with the browser session; with no demo user it goes to `/sign-in?error=demo-not-ready`. A return address is passed through `LocalUrlOrInbox`, and signing out goes to `/`.
- A provider is added only when its `Authentication:{Google|Microsoft}:ClientId` and `ClientSecret` are both configured, and the welcome page shows a button for each one that is. The secret comes from Azure Key Vault as `Authentication--Google--ClientSecret` or `Authentication--Microsoft--ClientSecret`, loaded when `KeyVault:Enabled` is true; with it false the app starts and only the development sign-in works. What the providers share is in `UseMortarUser`; a third one is a package, a name, a case in `SchemeOf` and a button.
- Microsoft is for personal accounts only (outlook.com, hotmail.com, live.com): the handler is pointed at the `consumers` endpoints, which an app registered for personal accounts needs. Its callback is `/signin-microsoft`. It gives no picture, so such a user has no avatar. Work and school accounts would need a registration for them and the `common` endpoints.
- The same person signing in with Google and with Microsoft is two users with two inboxes: nothing links them, by the rule above. Linking a second login to a signed-in user is not built.
- Data Protection keys are stored in the `DataProtectionKeys` table through `MortarDbContext`, so the app needs its database to issue or read a cookie.

## Data access

- EF Core through `IDbContextFactory<MortarDbContext>`, one context per operation. A scoped `DbContext` lives as long as the circuit and goes stale. `AddMortarServices` registers the factory from `ConnectionStrings:Mortar`.
- `await using var context = await contextFactory.CreateDbContextAsync(token);` stands alone, with a blank line before and after it.
- No repository or unit-of-work layer over EF Core.
- SQL Server is the only supported database for now, on LocalDB in development. Keep SQL Server-only features (full-text search, for one) behind an interface, so a second provider stays possible.
- No EF Core migrations. A schema change is a new numbered script in `sql/` that the maintainer runs, with the matching change in `MortarDbContext`; say in the handoff which script a change needs. Never edit a script that has been committed. `SchemaMappingTests` reads and writes every entity against a database built from the scripts, so extend it with each new table or column.
- Times are UTC in `datetime2(3)`; the context's convention converts every `DateTime`, so do not configure one per property.
- Tests run against LocalDB in a database of their own, built from the same scripts, never against the development database. Each test creates its own user, so tests sharing a database do not see each other's rows; `DatabaseFixture.CreateServicesForNewUserAsync` gives a test the services with a new user signed in. `CreateServicesFor(user, isReadOnly: true)` gives them for the same user signed in read only.
- A service that reads or changes a user's data takes the user id from `CurrentUser` and starts every query from `Access`: `VisibleTo(userId)` for what the user may see and `EditableBy(userId)` for what the user may change, on projects, items and labels alike. Do not write `OwnerId == userId` in a query, except for what only the owner does (a project's name, colour and deletion) and for views, which are personal. A change to a row that is missing or not the user's to change does nothing.
- A project is shared with its members (`ProjectMembers`, the role `Editor` or `Viewer`; the owner is `Projects.OwnerId` and has no row; the inbox is never shared). Sharing is by project: every item in a shared project is seen by its members, and one added to it belongs to the project's owner (`Item.OwnerId`), with who added it in `Item.CreatedById`. An item stays among its owner's projects, and one left with no project goes to its owner's inbox. A member gets an item with only the projects and labels the member has access to (`WithProjectsAndLabelsFor`). A service that returns projects sets `Project.Role`, the signed-in user's role, which is not stored; a page asks `Project.CanEdit` and `Project.CanHold(item)`. The order of the cards is each user's own: `Access.PositionFor` and `SetPosition` read and write `Project.Position` for the owner and `ProjectMember.Position` for a member. `SharingTests` holds the rules, so extend it with every new query.
- A member comes by an invitation, `SharingService`'s: the owner makes a link for an editor or a viewer on the project's members page (`Pages/Members.razor`, `/projects/{id}/members`, "Share" in `ProjectMenu`, "Members" for a member), and whoever opens `/invitations/{token}` (`Pages/Invitation.razor`) and presses Accept is a member. The token is shown once and only its SHA-256 hash is stored (`ProjectInvitations.TokenHash`); never store or log a token. An invitation works once and for a week (`SharingService.InvitationLifetime`), and one that is used or taken back is deleted. Opening the link changes nothing: accepting is a button, so a preview of the link does not use it up. The owner changes a role and takes a member out, a member leaves, and both take the project out of that member's views. `SharingService` calls `ProjectService.NotifyChanged` after a change to what the signed-in user sees, so the sidebar loads again. `SharingServiceTests` holds these rules.
- A star is each user's own (`ItemStars`, a row for a user's star on an item): whoever sees an item stars it, a viewer too, nobody sees another's star, and a star does not touch the item's `UpdatedAt`. `Item.IsStarred` is not stored: it reads `Item.Stars`, which `WithProjectsAndLabelsFor` loads with the signed-in user's star alone, so an item loaded another way says it has no star. A query asks `StarredBy(userId)`, never `IsStarred`. A member who leaves a project loses the stars on what they do not see any more (`OutOfSightOf`).
- `ItemService.GetAsync` loads who added the item (`Item.CreatedBy`), and `ItemDialog` names that user where it can be somebody else: on an item a member added and on every item of a project shared with the user. A list does not load it.
- What a viewer cannot change is disabled or left out, not refused with a message, the star apart: a row and the item's dialog ask whether a project of the item `CanEdit`, `LabelBar` has `CanEdit`, a card asks its project. A new control that changes an item or a label does the same.
- A user can be read only, as the demo's is: `MortarPrincipal.Create(user, isReadOnly: true)`. A query asks `CurrentUser.GetIdAsync()`. A method that changes something starts with `if (await currentUser.GetIdForWritingAsync() is not { } userId) return;`, which does nothing for a read-only user and raises `CurrentUser.ChangeRefused`; a method that returns what it creates asks `GetIdForCreatingAsync()`, which throws for one. Every new public method of a service that is not a query (its name does not start with `Get`) needs a call in `ReadOnlyUserTests`, and a test fails until it has one.
- The demo is one user that every visitor shares, built by `DemoService.EnsureAsync` from `DemoContent`: its login has the provider `demo` and `DemoContent.Version` as its key. Change the content and the version together, and the next start replaces the demo; it is also replaced when older than `Demo:RebuildAfterDays`. `DemoBuilder` runs it as the app starts, only while `Demo:Enabled` is true (on in Development, off otherwise), and a failure is logged without stopping the app. A new required column must be given a value in `DemoContent`, and `DemoServiceTests` say so when it is not.
- Business and data-access logic lives in services, registered through one `IServiceCollection` extension method. Do not copy a query into a second service; move it to the service that owns the entity and depend on that.

## Notes and work queue

- [notes/now.md](../notes/now.md) is the single queue: what waits on the maintainer, the roadmap, and what is done. [notes/README.md](../notes/README.md) says what the other pages hold.
- After work that changes implementation, behaviour, architecture or a decision, update `notes/now.md` and the owning plan in the same change. Record what remains and the validation actually performed.
- A plan in `notes/plans/` is settled before building. When its work lands, move what stays true into the README or this file and reduce the plan to what is open.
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
> Keep this document accurate. When a planned part is built, rewrite its section to describe what exists and drop "(planned)"; remove guidance that no longer applies.