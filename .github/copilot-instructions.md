# Copilot for Mortar

These repository instructions guide GitHub Copilot, Claude and similar AI assistants working on Mortar. `CLAUDE.md` and `AGENTS.md` point here; this file is the single source.

> [!NOTE]
> Mortar is at the very start. Breaking changes are acceptable when they move the project forward; call them out clearly.

## Project overview

Mortar is an open-source app for managing personal, work, home or any other projects in one place. An item lives once and can belong to several projects, the way a Gmail message carries several labels. It has a Gmail-style list with an inbox, labels, and a masonry card view. Projects can later be linked to GitHub Issues or Azure DevOps, and shared with other users.

- **Runtime:** .NET 11, nullable reference types and implicit usings enabled.
- **UI:** Blazor Web App with interactive server rendering, Bootstrap 6 (alpha).
- **Data (planned):** EF Core, database-agnostic; SQL Server (Azure SQL) first, SQLite for development and tests.
- **Authentication (planned):** cookie authentication with Google as the only external provider at first; no ASP.NET Core Identity.
- **Hosting (planned):** Azure App Service to start with; self-hostable.

"Planned" means decided and not built. The decisions and the open questions are in [notes/plans/foundation.md](../notes/plans/foundation.md). Do not write code that assumes a planned part exists; check the tree first.

## Repository structure

- `src/Mortar`: the Blazor Web App and, for now, the only project. `Program.cs` is the composition root; `Components/Layout` holds the layouts, `Components/Pages` the routable pages, `wwwroot` the static assets.
- `notes/`: working documents for the maintainer and AI sessions. [notes/now.md](../notes/now.md) is the page to open first; `notes/plans/` holds one document per piece of planned work.
- `.github/`: this file and [git-commit-instructions.md](git-commit-instructions.md), the full commit message rules.
- `Mortar.slnx`: the solution.

The solution is split into more projects (domain, data, integrations) only when the first code that needs the split arrives, not in advance.

## Build and run

```bash
dotnet build Mortar.slnx
dotnet run --project src/Mortar          # https://localhost:7291
```

There is no test project yet. Until there is one, validate a change with a build that has no warnings, and say so when a change was not run in the browser.

## Working norms

- **Leave finished work uncommitted.** The maintainer reviews file by file and commits what is approved. Never commit, push or open a pull request.
- Read [notes/now.md](../notes/now.md) and the plan it links before substantive work, and update both afterwards (see [Notes and work queue](#notes-and-work-queue)). The user's current request takes precedence over the queue.
- Inspect the existing implementation before proposing changes; do not invent APIs or patterns that are not in the repository.
- Keep changes focused. List nearby cleanup ideas as suggestions with a reason and an effort; apply them only after confirmation. Flag an obvious bug, a missing disposal or an async mistake with its severity.
- Reuse existing services, extensions and components. Search for one before adding a helper, a wrapper, a base class or a package.
- Do not introduce an unrelated framework or a large library (a component suite, a mediator, a repository layer) unless asked.
- Use descriptive, real-word identifier names. Single-letter names are for short-lived loop indices only.
- Never put a secret in `appsettings*.json`. Local secrets go in user secrets; a client ID and a callback path are public and can stay in configuration.

## Coding style and conventions

`.editorconfig` sets only the spelling languages, the encoding, the line endings and the whitespace; everything else is the Visual Studio default. The style rules below are not enforced by tooling, so follow them by hand.

- Use the latest C# features where they improve clarity: file-scoped namespaces, target-typed `new`, pattern matching, collection expressions, raw string literals, `required`/`init`, the `field` keyword, primary constructors where they reduce boilerplate.
- Use `var` when the type is obvious from the right-hand side or it improves readability.
- Keep nullable-reference warnings at zero. Avoid the null-forgiving operator (`!`) unless the invariant is obvious or documented.
- One public type per file. Avoid `#region`. Partial classes are for Blazor `.razor.cs` code-behind and generated code only.
- Private and internal fields are `_camelCase`; constants are `PascalCase`.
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
- A simple component stays in one `.razor` file; a complex one uses `.razor` with a `.razor.cs` code-behind.
- Component styles go in `.razor.css`. Use Bootstrap utilities and components before writing custom CSS.
- Keep JavaScript interop minimal; a collocated `.razor.js` module when it is needed.
- For communication across components prefer a scoped state service over a chain of cascading `EventCallback`s.

## Data access (planned)

- EF Core through `IDbContextFactory<TContext>`, one context per operation. A scoped `DbContext` lives as long as the circuit and goes stale.
- No repository or unit-of-work layer over EF Core.
- Database-agnostic: the provider is chosen in configuration, migrations live in one assembly per provider, and provider-specific features (full-text search, for one) sit behind an interface.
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