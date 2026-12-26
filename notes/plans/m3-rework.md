# M3, cards you arrange and refactoring round 3

Landed. Merged on 2026-12-25 from a plan, the maintainer's feedback on it and a second review, and agreed that day. Built between 2026-12-25 and 2026-12-26 in the steps below, each reviewed, tested and committed by the maintainer; step 10, the last, was committed on 2026-12-26 (0.3.0.0), and what its look at the whole found is mended and waits on the maintainer's review (0.3.0.1). What is under [Open](#open) stays open. The roadmap is [../now.md](../now.md). How each part works is said beside its code now: [Where to look](../../.github/copilot-instructions.md#where-to-look) in the instruction file names the types. What each step built and checked is in its commit.

## What M3 gives

1. Every card stays where you put it: in which column, and where in the column. Each number of columns has its own arrangement, and so has each view.
2. One item in many projects holds together: its notes are not lost when two people edit, each of its cards shows the same thing, and the database keeps the rules of sharing that only the services kept before.
3. The ground for GitHub sync (M4): an item that says how a change ended and when it was done, services that need no signed-in page, and pages that take a change from elsewhere in place.

The test it was built to pass, with the example of the [About page](../../src/Mortar.Web/Components/Pages/About.razor): put "Buy white paint" in Shopping and in Home DIY. Start typing another item on the Home DIY card, then tick the paint on the Shopping card. Both cards show it done at once, neither row moves and the half-typed text stays. A member of Shopping alone sees the tick and learns nothing of Home DIY.

It was a rework in steps and not a rewrite: Blazor with interactive server rendering, Bootstrap 6, the services over `IDbContextFactory`, SQL Server, the hand-written numbered scripts and the tests on LocalDB stayed, and each script converted the data that was there.

## Steps

| Step | What | Version | Script |
|---|---|---|---|
| 1 | Edits protected: the dialog knows what was edited, one save at a time, a conflict is shown, "Saved" is true | 0.2.3.0 | `008-item-version.sql` |
| 2 | Tests that upgrade a database that holds data, and tests of two changes at the same moment | 0.2.5.0 | none |
| 3 | The board holds each item once, so a tick shows on every card | 0.2.6.0 | none |
| 3a | The projects' layout: `Mortar.Core` for what needs no database, folders by area | 0.2.7.0 | none |
| 4 | Every card stays in the column and the place it is given, for each number of columns | 0.2.8.0 | `009-card-arrangements.sql` |
| 5 | Read models for the lists and the dialog, how a change ended, the caller set at the edge | 0.2.9.0 | none |
| 6 | An item's place in a project and its labels there, kept by the database | 0.2.10.0 | `010-item-placements.sql` |
| 7 | When an item was done and archived, and deleting one; three small changes after it | 0.2.11.0, 0.2.11.1 | `011-item-times.sql` |
| 8 | Saved searches: taken out by the maintainer on 2026-12-26, to M7; see [Saved searches](#saved-searches-for-m7) | | |
| 9 | A page takes a change in place, and a list keeps only the answer to its last load | 0.2.12.0 | none |
| | After step 9: a change shows in the user's other windows, and an add box keeps what is typed | 0.2.13.0 | none |
| | Two ideas of the maintainer's: a refresh button on the cards page, and an add box that previews the item | 0.2.14.0 | none |
| 10 | The instruction file cut to the conventions and where to look, and a look at the whole; see [Step 10](#step-10-on-2026-12-26) | 0.3.0.0 | none |
| | After step 10: the ten leftovers its look found, mended | 0.3.0.1 | none |

The hosted database has every script up to 011, run by the maintainer. On 2026-12-26 the eleven scripts were made into one, `sql/001-initial.sql`: the scripts this table names are in the repository's history.

## Decisions

R1 to R12 were the plan's, changed where the feedback asked; R13 to R20 came from the feedback. The reason for each is beside the code named.

| | Decision | Where it lives |
|---|---|---|
| R1 | An arrangement belongs to a number of columns and not to a layout's name | `ArrangementKey`, `CardColumns` |
| R2 | Each view has its own arrangements, and "All" has its own | `CardArrangement` |
| R3 | The inbox is a card like the others and can be moved | `CardPlaces` |
| R4 | Nothing has to be arranged: with no arrangement for the number of columns shown, one is dealt from the arrangement changed last in the view, else in "All", else from the default order | `CardPlaces` |
| R5 | A card that no arrangement holds goes to the bottom of the shortest column, the leftmost of equals | `CardPlaces` |
| R6 | An arrangement is one row of `CardArrangements` with the columns as JSON; the default order is one more row | `CardArrangement`, `sql/001-initial.sql` |
| R7 | A card dropped on another takes its place; every column ends in a zone that takes a drop; the menu has the four moves | `CardMoves`, `ProjectCard` |
| R8 | The dialog knows what the user edited, for the title and the notes separately | `ItemDraft` |
| R9 | `DoneAt` and `ArchivedAt` replace the two yes-or-no columns; a repeated command leaves the time alone | `ItemService`, `sql/001-initial.sql` |
| R10 | An item is deleted for good, by its owner alone, asked about first | `ItemService.DeleteAsync` |
| R11 | Saved searches | Not built; [below](#saved-searches-for-m7) |
| R12 | Who the caller is is settled at the edge, into the scoped `CurrentUser` | `CurrentUser`, `CurrentUserCircuitHandler`, `UseCurrentUser` |
| R13 | An item's place in a project is `ItemProject`, and a label on an item goes through it; the database's keys keep both | `ItemProject`, `ItemProjectLabel`, `sql/001-initial.sql` |
| R14 | One operation changes where an item is | `ItemPlacementService`, `ItemPlaces` |
| R15 | `Items.Version` is checked by the write that depends on what it read, and by no other | `ItemTextWriter`, `MortarDbContext` |
| R16 | A change says how it ended | `ChangeOutcome`, `ItemsChangeResult`, `ItemTextResult` |
| R17 | Pages read read models and not entities | `ItemQueries`, `BoardQueries`, `Summaries` |
| R18 | The board holds each item once | `Board` |
| R19 | `ChangeNotifier` says what changed, down to the items, and a page takes it in place | `ChangeNotice`, `ListedItems`, `ShownOrder`, `Board.Following` |
| R20 | The database is converted by numbered scripts that change it in place, each one transaction that checks what it did | `sql/`, `UpgradeTests` |

## Open

- **The add box's last gap.** A letter typed before the emptied box is back from the server is still lost: a tool that types with no pause after Enter lost one, a person's pace did not. Closing it takes a script in the page that empties the box in the browser. Not built: the maintainer's word.
- **A refresh button on the lists.** A list does not hear `ChangeNotifier.Refresh` yet. Not now, by the maintainer's word of 2026-12-26: the cards page is where it is used.
- **Additions to a project against its deletion.** Both read the project's row with an update lock inside their transaction. Not seen: several items added from the bar while a project that holds some of them is deleted, where the two take their locks in another order and SQL Server could end one as the victim of a deadlock.
- **"The owner or a member" written once in `Access`.** Left as it is: two questions in most rules. Worth another look only if EF Core translates one shared expression inside the rules for items and labels.
- **The spinner before the width is known.** A view with an arrangement shows `<Loading />` until the browser has said how wide the window is. Not looked at on a slow connection, where that wait is longest.
- **Not checked by a session in a browser,** in any step: Firefox, a touch screen, a drag with a real pointer, a second real account as a member of a shared project (the tests carry the rules), two instances of the app, and a user who asked for less motion. The maintainer tested each step in the browser and ran the scripts.

## Later: live pages

A page can take a change it is told of (R19), and `ChangeRelay` tells a user's other windows, through the app's memory. Telling somebody else, or a window on another instance, keeps a plan of its own, written when sharing is missed live or when M4 reaches webhooks, whichever comes first. That plan has to settle:

- **Who is told.** Everybody with a page open who sees the project. Either each change finds out the project's members, a query more for every change, or the pages are told which project changed and decide themselves. The relay is by user today, and `ChangeRelay.Join` is where a window says who it is.
- **One instance.** The news goes through the app's memory while Mortar runs as one instance; a second instance needs a message service behind the same class. Until then the cards page's refresh button reads again what another instance stored.
- **A change made outside a circuit,** in a request or a job, is passed on by nobody today, and nothing makes one yet; M4's sync will.

## For M4's plan

Agreed in M3, so that it did not build against it; built in M4.

- An item keeps [one external home](foundation.md#decisions) (D10). Mortar's notes are seen by the members who see the item and stay apart from the external description.
- **Authority.** An editor of Shopping can change an item that is also in a private project linked to a repository. An edit goes out only with authority through the linked project, a background job keeps to that too, and the private project and what it is linked to stay hidden from that editor.
- **Fields.** Which changes of title and of done travel, and in which direction. The issue's description stays apart, changes are followed for each synced field, and stars, layouts and Mortar's notes never go out.
- **Lifecycle.** Deleting here, ignoring what comes later, disconnecting and closing there are four things. What a later import does with an item that was deleted here is settled, and an import run twice makes nothing twice.
- **The caller.** A background job makes a scope of its own and tells `CurrentUser` whom it works for; a job for one connection is limited to its linked project.

The provider's tables and clients come with M4: import first, then push, then webhooks. M5 keeps the same edges for Azure DevOps.

## Saved searches, for M7

Decided as R11 and not built: the maintainer has had no need for one. It stands for the day it is built, and adds a table, `SavedSearches`.

A saved search is a name and the text of the search box, kept from the search page and listed in a section of its own in the sidebar. One that is started from a project's page can keep that project too, by its id: it stays in that project through a rename, says that it is not available when the project is deleted or access is lost, and searches everywhere only once the user takes the project off, never by itself. The id travels apart from the words, in the address too (`/search?projectId=42&q=login`), the list's key has both, and the project's name is read from the id; `project:website` typed by hand stays a search by name. A project's scope leaves the archived items out unless `in:archive` is asked for, as its page does. It replaces "saved views: a filter with a layout" of the first roadmap.

Why: the search has filters already, so nothing new has to be learnt. `project:website` finds by name, and two projects can be called Website. A card view stays what it is, a set of projects.

To prove when it is built: two searches with the same words in two projects called Website, one renamed, then deleted, where its search says that it is not available until the project is taken off; `ReadOnlyUserTests` and `UserData` take the new table in.

## Not proposed

- **The owner as a row of `ProjectMembers`.** `Projects.OwnerId` must stay, since items follow it, so the owner would be stored twice, and the database cannot make sure that every project has its owner's row: a missing one hides a project from its owner.
- **One filter behind every list.** A project's page finds its items by the project's id and the search by its name, and two projects can have one name, so a page cannot simply become a search.
- **Projects, labels and views loaded once for a circuit.** Nothing measured says the loading is slow, and a cache that is out of date is a worse fault than a few small queries.
- **One class for everything that is dragged.** A card or an item dragged on the cards page lives as long as the page, a label dragged from the sidebar as long as the circuit.
- **A new first script** in place of `001` to `007`: the databases that exist need the numbered scripts anyway, and there would be two histories to keep the same.
- **Tables for GitHub in M3.** They come with M4, when the first import shows what they must hold.
- **An order of one's own for the items in a project.** Not asked for: open first, then newest first, stays. If it is wanted it is one column in `ItemProjects`, at any time.
- **Moving a card by touch.** The browser's own drag does not work there; the menu does.
- **The masonry card wall** of the first roadmap: dropped on 2026-12-25, the columns being made in code (`CardGrid`).

## Step 10, on 2026-12-26

Version 0.3.0.0, no script, reviewed and committed: no code changed in it but comments. What its look found was mended after it, at the maintainer's word, as 0.3.0.1, reviewed and committed too.

- **The instruction file.** About 7,300 words where it was 14,900. It keeps what a session must know before it opens a file: the conventions, the "do not"s and the traps the build does not catch, each with the type to open; a table, "Where to look", of the types an area begins with; and a table of the components to reuse. What it said of how a part works went: two reviews compared every sentence of it with the comments in the code, found most of it said there already, and named the rest.
- **What went beside the code.** Twenty-two facts that only the file held are now in the comment of the type that owns them, in 21 files. Among them: `#` in an add box is kept for GitHub's issue numbers (`CapturedText`); what `App.razor` writes on `<html>`, and why a menu that changes a setting loads the page anew; the default order of the cards is written once and never overwritten (`CardArrangement`); a reset of an arrangement is not asked about (`CardOptions`); a list's page gets the refresh button only together with hearing it (`RefreshButton`).
- **Where the old file was wrong,** and the new one is not. Its two examples of a code-behind's constructor were of classes that have other ones. "Do not write `OwnerId == userId` in a service" was broader than the code, which asks so of a view, of the user's own inbox and of what the owner does to a member or an invitation. "No `<dialog>` in another component" forgot the drawer and the reconnect dialog. And it said the cards page alone hears a moved card, where the sidebar reads again too (the first of the list below).
- **The look at the whole.** Further reviews read every file of `src` and of the tests, the notes and `.github`, for what nine steps left behind. No bug was found, no dead code of substance, no marker of work left and no test without an assertion; the references between the projects run one way, and `Mortar.Core` and `Mortar.Domain` name neither EF Core nor the host.
    - Mended, comments alone: six that said what is no longer so, in eight files. Three guards named the error page as their reason, which is on the sign-in layout: it is the router that shows the shell to a visitor who is not signed in (`MainLayout`, `UserMenu`, `OtherWindows`). A card that changes column is made anew and not moved (`CardGrid`). A list is "open first" and not "newest first" (`ItemQueries`). And a line each in `BoardQueries`, `ProjectMenu` and `SharingTests`.
    - Mended, notes: what M3 replaced was still described in the notes of earlier milestones, `Project.Position` and `ProjectMembers.Position`, `ProjectService.Changed`, a count that did not follow a star, a bar that passed rows over without a word ([m1-items.md](m1-items.md), [m6-sharing.md](m6-sharing.md)). [foundation.md](foundation.md) has the model as it is and says where a decision moved on. [seasons.md](seasons.md) and [welcome-and-demo.md](welcome-and-demo.md) no longer say that committed work waits for review.
    - This plan is reduced to what stays, as the notes ask of a plan whose work landed: about 3,300 words where it had 21,200. Each step's review, with what was checked and what was not run, is in the history of this file (`git log -- notes/plans/m3-rework.md`).
- **Found, and mended after it** (0.3.0.1). Each was small and none a fault a user meets.
    1. The sidebar read its projects, views and label names again when a card was moved, in the user's other windows too. `NavMenu.OnChanged` passes `CardsArranged` by: the log of a moved card shows the cards page's queries and none of the sidebar's. An added item (`ItemCaptured`), found on the way, had the sidebar read its rows too and only counts again now, as a changed item does: the log shows the sidebar's count queries and none for its projects, views or label names. An import was not run; it announces its projects before its items, as before.
    2. Bootstrap's tooltip styles were compiled into the stylesheet and nothing used them. Their line is out of `custom.scss`, which names the tooltip among the components left out, as the instruction file does; the stylesheet is 4 KB lighter. What the forms bring of their own for a validation message stays.
    3. `DemoRefusal.razor.css` and `NewItemsLine.razor.css` held the same three declarations. Both files are gone for one class, `above-footer`, in `wwwroot/app.css`.
    4. `ProjectHeader` wrote its rename box out. It is `NameBox` now, as in the sidebar and in `ViewTabs`: smaller, with a cross for "Cancel", the focus in it as it opens, and Escape cancels. The row keeps its height.
    5. The star's button was written in `ItemRow` and in `ItemDialog`, each with a method of its own. It is `StarButton` now, beside `DoneTick`; the row's star says "Star" under the pointer, as the dialog's did.
    6. Tests in the wrong class. `ATick_SaysHowItEnded_AndWhatIsStored` went from `BoardQueriesTests` to `ItemServiceTests`, and the test of the board's order from `ProjectServiceTests` to `BoardQueriesTests`, both as they were. The two tests of `CapturedTextTests` that showed the same checklist are one, which asks what both asked: 489 tests where there were 490.
    7. The version of xunit.v3 is said in `tests/Directory.Build.props` alone: 4.0.4, which is what was resolved before.
    8. The About page names what it left out: the density of rows, the cards' layout, how they show labels and the view opened last; and two more cookies, the one that protects the forms, a session's, and the one of a sign-in with Google or Microsoft. The wording is the maintainer's to change.
    9. `.github/git-commit-instructions.md` lists the scopes commits have, and its examples name files that exist.
    10. The comment in `wwwroot/shortcuts.js` says what a list does now: a row goes only with its item.
- **Checked, step 10.** A build with no warnings, 490 tests, NDepend with the accepted issue alone, `npm run css:check`, and the format of every changed file. `App.razor` opens with a comment now: the page still begins with the doctype, read in the code the compiler makes of it. Every type, member and file the new instruction file names was looked up in the tree, and every link and anchor in it and in the notes was followed. No browser was run, nothing but comments and documents having changed.
- **Checked, the mends.** A build with no warnings, 489 tests, NDepend with the accepted issue alone, `npm run css:check` and the format of every changed file. In a browser, on a build and a database of the session's own, dropped afterwards: a rename saved with Enter and cancelled with Escape; a star by a click, by the S key and in the dialog, the sidebar's count following each; a tick and a star refused in the demo, with the message above the footer, on one line, on a wide and on a narrow window; the line of new items in a tab that was typed in while a second one added an item; the About page's two sentences as they are served; and the cookies a visit and the development sign-in set.
- **Not seen.** The cookie of a sign-in with Google or Microsoft: a build with no client for either does not set it. It is the framework's, and lasts the few minutes a sign-in takes.