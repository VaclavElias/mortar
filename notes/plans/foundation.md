# Foundation

The concept, the domain model and the decisions taken so far. Written 2026-12-02 from the first design conversation and revised 2026-12-04 with the maintainer's answers to Q1 to Q7, when only the app shell was built. A decision that moved on since says so in its row. What is built is in [../now.md](../now.md), the roadmap that orders the work.

## Concept

One item, many contexts. An item ("renew the car insurance", "fix the login bug") lives once and shows up in every project it belongs to, the way a Gmail message carries several labels. Most tools force an item into exactly one project; Mortar does not.

- A **project** is a container: it has an owner and members, can be shared, and can be linked to an external source (a GitHub repository, an Azure DevOps project).
- The **inbox** is a project too: every user has one, it cannot be deleted or shared, and a new item lands in it. An item therefore always belongs to at least one project.
- A **label** belongs to a project. A new project starts with a default set, as a GitHub repository does. An item in two projects can carry labels of both.
- A **saved view** is a filter with a layout. The list and the card wall are two layouts of the same query. (Neither was built as written here: the card wall was dropped on 2026-12-25, a view became a set of projects for the cards page, and M3 decided on [saved searches](m3-rework.md#saved-searches-for-m7) in the place of saved views, which wait in M7.)

## Domain model

```text
User ─< UserLogin                (Provider, ProviderKey)
User ─< Project ─< ProjectMember >─ User     (Role; IsInbox on the project)
Project ─< Label
Project ─< ProjectInvitation     (a link that works once; only the hash of its token is kept)
Item ─< ItemProject >─ Project   (an item's place in a project)
ItemProject ─< ItemProjectLabel >─ Label     (a label on an item, in the label's own project)
Item ─< ItemStar >─ User         (each user's own star)
User ─< View >─< Project         (a set of projects for the cards page)
User ─< CardArrangement          (where the user put the cards, for a view and a number of columns)

Not built, with M4 and M7:
Item ─< ExternalLink             (Provider, ExternalId, Url, RemoteUpdatedAt, LastSyncedAt)
Project ─ ProjectSource?         (Provider, repository or organisation and project, ConnectionId)
SavedSearch                      (owner, name, the text of the search)
```

An item in M1 has a title, a Markdown body, done or not done, starred, archived, and created and updated times. Since M6 a star is each user's own, and since M3 an item says when it was done and when it was archived.

## Decisions

| # | Decision | Why |
|---|---|---|
| D1 | Blazor Web App with interactive server rendering, on .NET 11 | The maintainer's choice; one project, no API layer between UI and services |
| D2 | Bootstrap 6 (Alpha 2 to start), from the precompiled CSS and the ES module bundle; compiled from Bootstrap's Sass since 2026-12-18 | The maintainer's choice |
| D3 | Cookie authentication with the Google handler, and Microsoft's for personal accounts since 2026-12-09; no ASP.NET Core Identity | No passwords, two-factor or email confirmation to manage; Identity gives nothing for sharing |
| D4 | Own `User` and `UserLogin` tables, keyed on the provider's subject, not on the email address | An email address can change; a second provider is then a row, not a schema change |
| D5 | Sign-in and sign-out are minimal API endpoints | An interactive component cannot set a cookie |
| D6 | Sign-in and integration access are separate: a GitHub or Azure DevOps connection is its own flow, its token stored encrypted with Data Protection | Signing in with Google says nothing about a repository |
| D7 | Data Protection keys are persisted (database or blob storage) | Otherwise a restart signs everyone out and makes the stored tokens unreadable |
| D8 | EF Core through `IDbContextFactory`, one context per operation | A scoped context lives as long as the circuit |
| D9 | SQL Server is the only supported database for now: LocalDB in development, Azure SQL when hosted. The code avoids SQL Server-only features so another provider stays possible (2026-12-04, replaces "database-agnostic with SQLite"). The locked reads of M3 are SQL Server's, and are written in `MortarDbContext` alone | Hand-written scripts would otherwise be written once per database |
| D10 | An item has at most one home external link; its other project memberships are local | A GitHub issue lives in exactly one repository |
| D11 | Visibility is checked per project membership, not per item | A collaborator on a shared project must not learn that an item is also in a private one |
| D12 | Sync is built in the order import, push, webhooks; conflicts are settled per field, last writer wins | Enough for a personal tool; full conflict resolution is not worth its cost |
| D13 | One abstraction for an external source, implemented once for GitHub and once for Azure DevOps | M5 is then the second implementation, not a second design |
| D14 | Hosting is the maintainer's to research and decide (2026-12-04); decided since: an Azure web app, which a workflow run by hand deploys | Options noted: Azure App Service with the Azure SQL free offer or Basic DTU; a small VPS |
| D15 | The solution is split when EF Core arrives in M1, in layers: `Mortar.Domain` (entities), `Mortar.Infrastructure` (the `DbContext`, external clients), a services project, the web project on top. The exact shape is settled in the M1 plan. M3 added `Mortar.Core` between the domain and the services, for what needs no database (step 3a of [m3-rework.md](m3-rework.md#steps)) | The maintainer wants an onion-style split; strict onion and "no repository layer" (D8) pull against each other, so the M1 plan says where services live |
| D16 | The inbox is a per-user project that cannot be deleted or shared (2026-12-04) | One rule for every item: it belongs to a project, and labels need no second kind |
| D17 | Labels belong to a project, with a default set for a new project. GitHub labels sync into Mortar one way, for the labels the user chooses (2026-12-04) | Members of a project share its labels; GitHub stays the owner of its own |
| D18 | Schema changes are hand-written SQL scripts, run by the maintainer; no EF Core migrations (2026-12-04). The eleven scripts there were by 2026-12-26 were made into one that day, `sql/001-initial.sql`, the whole schema as it stood | The maintainer's choice; the schema had settled, and whoever starts with Mortar runs one script |
| D19 | The GitHub connection is a GitHub App (2026-12-04) | Installed on chosen repositories; delivers webhooks |
| D20 | Tests from M1: xUnit v3 on Microsoft Testing Platform against LocalDB. A test run builds its own database from the SQL scripts and drops it; each test creates its own user, so tests do not see each other's rows. No Linux CI for the tests (2026-12-04); a workflow checks the compiled stylesheet since 2026-12-18 | The same engine as production; the scripts are tested too; development data is never touched |
| D21 | The notes folder is tracked and public; no secrets in it (2026-12-04) | An open-source project can show its plan |
| D22 | The shell is Gmail-style: a top bar with search, a sidebar with the views, projects and labels that is inline from 1024px and a drawer below (built and accepted 2026-12-04) | The list is the product; the navigation stays out of its way |
| D23 | Adding an item to another project takes it out of the inbox; removing its last project puts it back (2026-12-04) | As archiving does in Gmail; the inbox holds only what is not sorted yet |
| D24 | An inbox item carries only the inbox's own labels, and they do not follow it into another project; "copy label to project" can come later (2026-12-04) | Follows from D17; simple first |
| D25 | Bootstrap 6 classes first; a class of Mortar's own only where Bootstrap has none (2026-12-04) | The maintainer's rule; less CSS to keep, and light and dark come for free |
| D26 | A light and dark switch in the top bar, kept in the browser's local storage; without a choice the system setting is followed (2026-12-04, built) | Both modes are tested from the start |

## Open questions

None. Q10 to Q15 were settled on 2026-12-05 and are in [m1-items.md](m1-items.md#settled-questions).

## Steps

The milestones M0 to M7 in [../now.md](../now.md#1-roadmap), reordered on 2026-12-07: everyday use is M2 and sharing went last, as M6. M7, named on 2026-12-26, is what has no date yet, saved searches first. Each milestone gets its own plan in this folder before it starts; this page is then reduced to the decisions table.