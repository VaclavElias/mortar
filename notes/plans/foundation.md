# Foundation

The concept, the domain model, the decisions taken so far and the questions still open. Written 2026-12-02 from the first design conversation; nothing here is built. The roadmap that orders the work is [../now.md](../now.md).

## Concept

One item, many contexts. An item ("renew the car insurance", "fix the login bug") lives once and shows up in every project it belongs to, the way a Gmail message carries several labels. Most tools force an item into exactly one project; Mortar does not.

- A **project** is a container: it has an owner and members, can be shared, and can be linked to an external source (a GitHub repository, an Azure DevOps project).
- A **label** is a personal tag that cuts across projects (`waiting`, `quick-win`, `errands`). Labels are never shared and never synced.
- The **inbox** holds the items that belong to no project yet: capture first, sort later.
- A **saved view** is a filter with a layout. The list and the card wall are two layouts of the same query.

## Domain model

```text
User ─< UserLogin                (Provider, ProviderKey)
User ─< Project ─< ProjectMember >─ User     (Role)
Item >─< Project                 (ItemProject)
Item >─< Label                   (ItemLabel; a label belongs to one user)
Item ─< ExternalLink             (Provider, ExternalId, Url, RemoteUpdatedAt, LastSyncedAt)
Project ─ ProjectSource?         (Provider, repository or organisation and project, ConnectionId)
SavedView                        (owner, filter, layout: List or Cards)
```

## Decisions

| # | Decision | Why |
|---|---|---|
| D1 | Blazor Web App with interactive server rendering, on .NET 11 | The maintainer's choice; one project, no API layer between UI and services |
| D2 | Bootstrap 6 (Alpha 2 to start) | The maintainer's choice |
| D3 | Cookie authentication with the Google handler; no ASP.NET Core Identity | No passwords, two-factor or email confirmation to manage; Identity gives nothing for sharing |
| D4 | Own `User` and `UserLogin` tables, keyed on the provider's subject, not on the email address | An email address can change; a second provider is then a row, not a migration |
| D5 | Sign-in and sign-out are minimal API endpoints | An interactive component cannot set a cookie |
| D6 | Sign-in and integration access are separate: a GitHub or Azure DevOps connection is its own flow, its token stored encrypted with Data Protection | Signing in with Google says nothing about a repository |
| D7 | Data Protection keys are persisted (database or blob storage) | Otherwise a restart signs everyone out and makes the stored tokens unreadable |
| D8 | EF Core through `IDbContextFactory`, one context per operation | A scoped context lives as long as the circuit |
| D9 | Database-agnostic: provider chosen in configuration, SQL Server first, SQLite for development and tests | Azure SQL now, a cheaper host later |
| D10 | An item has at most one home external link; its other project memberships are local | A GitHub issue lives in exactly one repository |
| D11 | Visibility is checked per project membership, not per item | A collaborator on a shared project must not learn that an item is also in a private one |
| D12 | Sync is built in the order import, push, webhooks; conflicts are settled per field, last writer wins | Enough for a personal tool; full conflict resolution is not worth its cost |
| D13 | One abstraction for an external source, implemented once for GitHub and once for Azure DevOps | M5 is then the second implementation, not a second design |
| D14 | Hosting starts on Azure App Service (a paid basic tier, since the free one limits WebSockets) with the Azure SQL free offer | Fits the developer subscription's credit; prices to be checked when M1 is done |
| D15 | The solution stays one project until code needs a split | No empty projects |

## Open questions

Each has my recommendation first; answer with the number and a word.

- **Q1, the fields of an item.** Recommended for M1: title, a Markdown body, done or not done, starred, archived, created and updated times. Left for later: due date, priority, custom statuses. Is that enough to start?
- **Q2, who owns a label.** Recommended: the user, as in Gmail, so a label is never visible to a collaborator. The alternative is labels per project, which sync could map to GitHub labels.
- **Q3, the notes folder.** It is tracked in git and so public, which suits an open-source project. The toolkit keeps its notes untracked; say if Mortar should too.
- **Q4, the solution split.** Recommended when EF Core arrives in M1: `Mortar.Core` (entities, services) and `Mortar.Data` with one migrations assembly per provider, the web project on top. Or stay with one project and folders until M3.
- **Q5, schema changes.** Recommended: EF Core migrations, one assembly per provider, since hand-written SQL scripts would have to be written once per database.
- **Q6, the GitHub connection.** Recommended: a GitHub App, which a user installs on chosen repositories and which delivers webhooks; an OAuth app is simpler and reads everything the user can.
- **Q7, tests.** Recommended: a test project from M1, xUnit v3 on Microsoft Testing Platform with SQLite in memory, covering the services. Or no tests until the model settles.

## Steps

The milestones M0 to M5 in [../now.md](../now.md#1-roadmap). Each milestone gets its own plan in this folder before it starts; this page is then reduced to the decisions table.