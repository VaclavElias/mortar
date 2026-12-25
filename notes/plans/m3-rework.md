# M3, cards you arrange and refactoring round 3

Merged 2026-12-25 from the plan of that day and the feedback on it, which this page takes in whole. The maintainer agreed the six directions below. The design, the order of work and the conversion of the database wait on the maintainer's go-ahead, and nothing here is built. The masonry card wall stays dropped, by the maintainer's decision: cards that stay where they are put do what it was wanted for. The roadmap is [../now.md](../now.md).

## Goal

1. Every card stays where you put it: in which column, and where in the column. Each number of columns has its own arrangement, so on one screen each layout has.
2. One item in many projects holds together: its notes are not lost, each of its cards shows the same thing, and the database keeps the rules of sharing that only the services keep today.
3. The ground is ready for GitHub sync (M4): what an item can say, services that need no signed-in page, and pages that can take a change from elsewhere.

This is a rework in steps and not a rewrite. What stays: Blazor with interactive server rendering, Bootstrap 6, the four projects, the services over `IDbContextFactory`, SQL Server, the hand-written numbered scripts and the tests on LocalDB; `Projects.OwnerId` as the one record of who owns a project, `Access` as the one place for who sees what, the inbox as a project, personal stars and the read-only demo. The data stays too: each script converts what is there.

## The test

The [About page](../../src/Mortar.Web/Components/Pages/About.razor) has the example. Put "Buy white paint" in Shopping and in Home DIY. Start typing another item on the Home DIY card, then tick the paint on the Shopping card. Both cards show it done at once, neither row moves and the half-typed text stays. A member of Shopping alone sees the tick and learns nothing of Home DIY.

## Agreed directions

| | Direction | Where it lands |
|---|---|---|
| A1 | An item's place in a project is an entity of its own, `ItemProject`, and a project's labels go on the item through it | R13, R14; step 6. The database then keeps S8 to S10 of [m6-sharing.md](m6-sharing.md#decisions) |
| A2 | Pages read read models, and the services are split where their responsibilities differ | R17, R18; steps 3 and 5 |
| A3 | Two people who edit the same notes are warned, and the user's draft is kept | R8, R15, R16; step 1 |
| A4 | Mortar's notes stay apart from an external issue's description | [For M4's plan](#for-m4s-plan) |
| A5 | The ground for live updates is laid in M3 | R19; step 9. Delivery across tabs and users keeps a plan of its own, see [Later: live pages](#later-live-pages) |
| A6 | The maintainer's data is carried forward in a practical way; a fresh database is acceptable if it makes the redesign simpler | R20; [Converting the database](#converting-the-database) |

## What the review found

| | Finding | Where | Why it matters | What is done |
|---|---|---|---|---|
| F1 | The cards have one order, dealt left to right in code, so no card can be put in a column | `CardColumns.Deal`, `Projects.Position`, `ProjectMembers.Position` | The maintainer's request | Step 4 |
| F2 | Who owns a project and who is a member are kept in two ways, so most access rules ask two questions | 16 conditions, most of them in `Access` | Each new rule must remember both | Left: `Projects.OwnerId` stays the one record, see [Not proposed](#not-proposed) |
| F3 | Saving an item writes its title and its notes together | `ItemService.UpdateAsync`, `ItemDialog.SaveTextAsync` | Somebody who changes the title with a dialog that was opened earlier puts the old notes back over newer ones | Step 1 |
| F4 | A change is heard only in the browser tab that made it, and only as a kind of change | `ChangeNotifier`, one per circuit | Members do not see each other's changes, and an issue that arrives from GitHub would not show | Step 9 within a page; delivery later |
| F5 | A service can work only for somebody who is signed in to a page | `CurrentUser` | A sync that runs in the background has nobody signed in, and the export endpoint already sets the signed-in user by hand | Step 5 |
| F6 | The page of a label, a project, the inbox, Starred and the archive each has a rule of its own, and the search has another for the same thing | the `Get` methods of `ItemService` that list a page, and `SearchQuery` | The two are kept the same by hand | Left, see [Not proposed](#not-proposed); step 8 gives a saved search its project by id |
| F7 | An item knows that it is done or archived, not when | `Items.IsDone`, `Items.IsArchived` | The archive cannot show the last archived first, and GitHub sends the time an issue was closed | Step 7 |
| F8 | An item cannot be deleted, only archived, though Q15 of [m1-items.md](m1-items.md#settled-questions) says it can | no method and no button | A wrong item stays for ever | Step 7 |
| F9 | A row of a list, an item on a card and the dialog each hold their own done tick, and three classes each remember what is dragged | `ItemRow`, `ProjectCard`, `ItemDialog`; `CardDrag`, `LabelDrag`, `ItemList` | A change is made two or three times | Step 3 for the tick and the card's item; the drags are left |
| F10 | The sidebar, the list, the cards and the dialog each load the projects, and most the labels or the views too | `GetProjectsAsync` is called from five components | Opening one item loads every project and label again | Left until it is measured, see [Not proposed](#not-proposed) |
| F11 | The dialog compares its text boxes with the item it loaded last. A star reloads the item and keeps the boxes | `ItemDialog.ReloadItemAsync`, `SaveTextAsync` | Notes changed in another tab then look like the user's own edit, and closing the dialog writes the old notes back, though the user never touched them | Step 1 |
| F12 | A change that finds nothing it may change returns as if it had worked | `ItemService.ChangeAsync`; the dialog's "Saved" | "Saved" shows for an item that is gone or that the user lost access to | Steps 1 and 5 |
| F13 | An item's projects and its labels are linked separately, so only the service keeps a label off an item outside the label's project, and an item out of another owner's projects | `ItemProjects`, `ItemLabels` in [001-initial.sql](../../sql/001-initial.sql) | One wrong query puts an item on somebody else's card | Step 6 |
| F14 | The inbox rule is applied in several places, and two people who each take an item out of one of its last two projects at the same moment leave it in no project | `ItemService.ChangeProjectsAsync`, `ProjectService.DeleteAsync`; the import places items itself | An item in no project shows on no page of its own | Step 6, with the row version of step 1 |
| F15 | The same item on two cards is two copies | `ProjectService.GetBoardAsync`, `ProjectCard.ToggleDoneAsync` | A tick on one card does not show on the other until the cards load again: [the test](#the-test) fails today | Step 3 |
| F16 | What a page shows about the signed-in user rides on the entities | `Project.Role`, set by whichever service loaded the project; `Item.IsStarred`, right only when the item was loaded with that user's star | An item or a project loaded another way says the wrong thing, without an error | Step 5 |

## Decisions

R1 to R12 are the plan's, changed where the feedback asked; R13 to R20 come from the feedback.

### Cards

| | Decision | Why |
|---|---|---|
| R1 | An arrangement belongs to a **number of columns** and not to the layout's name | "Standard" is 4 across on a wide screen and 3 on a smaller one, and four columns do not fit in three. Switching from Standard to Narrow on one screen goes from 4 to 6, so each still has its own. Two layouts that both give 6 share one |
| R2 | Each view has its own arrangements, and "All" has its own | A view shows a few of the projects; the places they have in "All" would leave empty columns |
| R3 | The inbox is a card like the others and can be moved. It starts first | One rule for every card |
| R4 | Nothing has to be arranged. Where a view has no arrangement for the number of columns shown, one is made from the arrangement changed last in that view, or else from the one changed last in "All", or else from the default order (R6): its cards are read across, the first of every column, then the second of every column, those the view does not show are left out, and the rest are dealt into the columns as cards are dealt today. It is stored only when something is moved, and then whole, as it is shown | What was arranged on a wide screen carries over to a narrower window, and a new view starts in the user's order. Until something is moved, everything looks as it does today |
| R5 | A card that an arrangement does not hold, such as a new project's, goes to the bottom of the column with the fewest cards, the leftmost of equals. Several go in the order the projects were made, the inbox first. The ids an arrangement holds are matched against the projects the user sees in the view: one that is gone or not in the view is passed over, one that comes twice counts once, and JSON that cannot be read counts as no arrangement | A new project never moves the others, and a stored id never grants access. With no arrangement at all, as for a new user, this rule alone gives today's order |
| R6 | An arrangement is one row of `CardArrangements` (user, view, number of columns, when it was changed) with the columns as JSON: `[[1,7],[3],[],[9]]`. The **default order** is one more row, for "All" and with no number of columns, holding one list: the script writes the order the cards have today into it, nothing overwrites it, and R4 starts from it until something is arranged | An arrangement is read and written whole and nothing searches in it. Two screens of different widths do not overwrite each other. Two tabs of one width do, and the later move wins: an arrangement is the user's own, and nothing is lost but a move |
| R7 | A card dropped on another takes its place, and that card and those below it move down. Every column ends in a zone that takes a drop, which is all there is of an empty column. The card's menu has Move up, down, left and right, for a touch screen and the keyboard; left and right keep the card's height in the next column, or go to its end when it is shorter. "Reset this arrangement" forgets the one shown, and R4 makes one again; it is within reach on a narrow screen too, where the Layout menu is hidden today. A half-typed add box is kept by the page, by project, so it stays when its card changes column or the window its width | Where on a card the pointer is cannot be known without a script; which card it is over can. Every drag keeps a menu that does the same |

### Editing

| | Decision | Why |
|---|---|---|
| R8 | The dialog knows what the user edited: an `ItemDraft` keeps, for the title and for the notes separately, the text as it was loaded and the text as it is now. Only an edited field is saved, and only while the stored text is still what was loaded; where both changed, the user sees both and chooses. See [Editing without losing text](#editing-without-losing-text) | F3, F11. This is a rule for editing in Mortar; D12 of [foundation.md](foundation.md#decisions) is about sync |
| R15 | `Items` gets a row version (`rowversion`). A save loads the item, compares the stored text with the draft's original in code, writes, and starts again when the row changed in between | Compared by the database, "Buy paint" equals "buy PAINT  " in the default collation (tried), so a change of capitals or of spaces at the end would pass unseen. The same column makes the second of two changes to an item's projects start again (F14) |
| R16 | A change says how it ended, where that matters to the user: `Saved`, `Unchanged`, `Conflict`, `Unavailable` or `ReadOnly`. An item that is gone and one the user lost access to are both `Unavailable`. "Saved" shows only after `Saved`, and an action on several items says how many it changed and how many it passed over | F12 |

### Items and where they are

| | Decision | Why |
|---|---|---|
| R9 | `DoneAt` and `ArchivedAt` replace the two yes-or-no columns. A time is set only when the state changes and cleared when the item is opened again or taken out of the archive; a command that is repeated leaves it alone, and a write that changes nothing leaves `UpdatedAt` alone, as a star does. The archive lists the last archived first | F7. For what is done or archived already the script takes `UpdatedAt`, as an estimate |
| R10 | An item is deleted for good: in the archive, one or several, and in its dialog, asked about first, the question saying that it goes from every project that holds it. Only the owner of the item deletes | F8. An editor can archive, which can be undone |
| R13 | An item's place in a project is a row of `ItemProjects`, mapped as the entity `ItemProject`, and a label on an item is a row of `ItemProjectLabels` (item, project, label), whose keys say that the item is in the project and that the label is the project's. `ItemProjects` carries the owner too, with keys to `Items (Id, OwnerId)` and `Projects (Id, OwnerId)`, so an item is only in its owner's projects. See [Placement in the database](#placement-in-the-database) | F13. S8, and the rule that a label goes only on an item of its project, are kept by the database, and a label leaves with the placement by itself |
| R14 | One operation changes where an item is, `ItemPlacementService`: a move, a removal, a deleted project and the import all go through it. It counts the projects the editor does not see too, takes the inbox's placement away when an item is filed and puts it back when the last other project goes | F14. The inbox rule, D23, in one place |

### Structure

| | Decision | Why |
|---|---|---|
| R12 | Who the caller is is settled at the edge: a page, an endpoint or a trusted job says it once, into the scoped `CurrentUser`, and the services keep asking that. The demo's guard and `Access` hold on every path. A job for one connection is limited to its linked project, when M4 brings one | F5. Handing the caller to every method would touch every call and let a component hand over the wrong one |
| R17 | Pages read read models and not entities: `ItemSummary` for a row, `ItemDetails` for the dialog, and the board's own. Each says the signed-in user's star and what the user may do, in a project and to the item, separately. The services are split by what they answer for, see [Services and components](#services-and-components) | F16, and with R13 an item's projects and labels are no longer two plain lists |
| R18 | The board holds each item once: the visible projects, the ids of the items on each card and one summary for each item. A confirmed change is applied once, by the item's id, and every card that shows the item is drawn again in place | F15, [the test](#the-test) |
| R19 | `ChangeNotifier` says what changed, down to the items, within the circuit. A page updates a tick and a count in place; a new item waits behind a "New items" line while somebody is typing or dragging; an open draft is protected, and what the user sees is checked again when access changes | F4. The pages are then ready for news from elsewhere, whoever delivers it |

### Search and the database

| | Decision | Why |
|---|---|---|
| R11 | A saved search is a name and the text of the search box, kept from the search page and listed in a section of its own in the sidebar. One that is started from a project's page can keep that project too, by its id: it stays in that project through a rename, says that it is not available when the project is deleted or access is lost, and searches everywhere once the user takes the project off. It replaces "saved views: a filter with a layout" of the first roadmap | The search has filters already, so nothing new has to be learnt. `project:website` finds by name, and two projects can be called Website (F6). A card view stays what it is, a set of projects |
| R20 | The database is converted by numbered scripts that change it in place, each one transaction that checks what it did and stops on a mismatch. A table whose rows are copied into a new one is kept until a later script. See [Converting the database](#converting-the-database) | No table of this design changes shape under its own name. Renaming the old tables and copying from them, as the maintainer suggested, or a fresh database, stay open if the rehearsal shows that one of them is simpler |

## Steps

Each is left for review by itself, and the check says what it has to prove. A step with a script needs the script run and the new version started together where the script takes something away. Script numbers are given when a step is built.

| Step | Work | Findings and decisions | Script | Check |
|---|---|---|---|---|
| 1 | **Protect edits.** `ItemDraft`, one save at a time, the row version, and the outcomes of the dialog's saves | F3, F11, F12; R8, R15, R16 | Adds `Items.Version` | Two tabs; a star while editing; the same notes changed in both; access lost; Save, close and Back |
| 2 | **Upgrade and concurrency tests.** A test builds a database at version 7 from the scripts, fills it by SQL, runs the later scripts and checks what came out; another runs two changes at the same moment | R20 | None | An empty database still builds; each later script brings its own conversion test |
| 3 | **The board.** `BoardQueries` as the first read model, the board's state by item id, `CardItem`, one `DoneTick` with what it does after the demo's refused tick, and the add boxes' text kept by the page | F9, F15; R17, R18 | None | [The test](#the-test), with neither row moving |
| 4 | **Arrange the cards.** `CardArrangementService`; `CardDrag` is rewritten, since a drop now has a column and a place; "Move earlier" and "Move later" give way to the four moves. Placing the cards is plain code beside `CardColumns`, tested without a database. The demo's order moves into `DemoContent` | F1; R1 to R7 | Adds `CardArrangements` with each user's default order, drops both `Position` columns | Different widths, views, empty columns, reset, two tabs at one width, the add boxes' text |
| 5 | **Queries, changes and the caller.** `ItemQueries` with `ItemSummary` and `ItemDetails` for the lists and the dialog, the outcomes for every change, the caller set at the edge | F5, F12, F16; R12, R16, R17 | None | Owner, editor, viewer, demo and export behave as before |
| 6 | **Placements and a project's labels.** `ItemProject`, `ItemProjectLabels`, the owner's keys, `ItemPlacementService` | F13, F14; R13, R14 | Adds the keys and `ItemProjectLabels`, copies `ItemLabels` into it and leaves `ItemLabels` | Links that do not match are refused; the last two placements removed at the same moment; a project deleted; hidden projects counted |
| 7 | **Times and deleting** | F7, F8; R9, R10 | Adds the two times, drops the two bits and `ItemLabels` | Repeated commands, the archive's order, rows of several owners selected, account deletion, the demo, a CSV round trip |
| 8 | **Saved searches**, then the project kept by id | F6; R11 | Adds `SavedSearches` | Two projects of one name, a rename, access taken away |
| 9 | **Changes heard in place** | F4; R19 | None | Notifications made up for the purpose: an edit, a new item while typing and while dragging, a draft open, access taken away |
| 10 | **The instructions, and a look at the whole.** `.github/copilot-instructions.md` has grown to about 10,000 words, which every session reads. Cut to the conventions and the links, the reasons moved beside the code they explain | | None | Nothing a session needs is lost |

Step 1 is first because notes can be lost until it is done. Steps 3 and 4 bring what was asked for, and the cards are built once, on the board's new state. Step 5 comes before step 6 so that the change of tables reaches the queries and the services and not every component. Step 10 depends on no other step and can move earlier: the sooner it is done, the less every later session reads.

## Editing without losing text

R8 and R16 in detail.

- **The draft.** It remembers the title and the notes as they were loaded, each by itself. A reload, as after a star, brings a field the user has not touched up to date, and keeps both texts of one the user has.
- **Saving.** Only an edited field is saved, so a title changed in one tab and notes changed in another both go through. Where the stored notes already are what the draft holds, nothing is left to save.
- **A conflict.** The stored notes and the draft have both changed, and differ. The dialog shows both, and the user copies the draft, takes the stored text or knowingly replaces it.
- **One save at a time.** Leaving a box, "Save", closing and Back wait for each other, so an older save cannot finish over a newer one, and what is typed during a save is kept.
- **Leaving.** A conflict that is found as the page is left has no dialog to show it. Proposed: the draft is kept for the circuit, and a strip in the shell offers to open the item with it. To be tried with Back before a longer life for the draft is chosen.

## What belongs where

| Where | What |
|---|---|
| The item | Its owner, who added it, the title, Mortar's notes, done and archived |
| The project | Its owner, name, colour, members and the labels it offers |
| The item in a project | That it is there, and the labels put on it there |
| The user | Stars, views, arrangements, saved searches and settings |
| The external source, from M4 | What it is there, its description and the state of the sync |

## Placement in the database

| Table | Key | What the keys say |
|---|---|---|
| `ItemProjects` | `(ItemId, ProjectId)`, with `OwnerId` | The item and the project have that owner: keys to `Items (Id, OwnerId)` and `Projects (Id, OwnerId)`, each of which gets a unique key for it |
| `ItemProjectLabels` | `(ItemId, ProjectId, LabelId)` | The item is in the project, `(ItemId, ProjectId)` in `ItemProjects`, and the label is the project's, `(ProjectId, LabelId)` in `Labels`, which gets a unique key for it |

Tried on LocalDB on 2026-12-25, in a database made for it and dropped again:

- SQL Server refuses a cascade from both the placement and the label, since a deleted project would reach a row by two ways. The cascade is from the placement, and the label's key has none.
- With that, the database refused an item in another owner's project, another project's label on a placement, and a label where the item is not placed. An item that left a project lost its labels there, and deleting a project or an item cleaned up after itself.
- Deleting a label that is on an item was refused, so `LabelService` takes the label off its items first.

A date, who placed an item and an order of the items in a project are added when something uses them.

## Converting the database

R20. One real user, the maintainer, and the hosted database.

1. **Rehearse.** Step 2's test builds a database at version 7 and fills it: two users with different orders of their cards, an item in a private and in a shared project, labels of one name in both, stars, views and archived items. Each script is also run against a copy of the real data before it is handed over.
2. **Before the real run.** Writes are paused and a backup that can be restored is taken.
3. **Each script** is one transaction with `SchemaVersions` written in it, names its columns in every `INSERT ... SELECT`, and keeps the ids. Sign-in records and Data Protection keys are not touched; the demo can be rebuilt.
4. **The relationships.** `ItemLabels.LabelId` joined to `Labels.Id` gives the project of each label on an item: a label put on in Home DIY stays there even when Shopping has one of the same name. A label whose project does not hold the item, or owners that do not match, stop the script. Each user's default order is built from both `Projects.Position` and `ProjectMembers.Position` before either goes.
5. **Checks inside the transaction.** The counts both ways, who is in the inbox, the labels, what members see, stars, views, settings and the order of the cards. A mismatch rolls everything back.
6. **Afterwards.** Sign in and add an item before writes are let in again. If that fails, the backup and the version before go back together. A table that was copied from is dropped by a later script, once the copy has been lived with.

The numbered history stays, and no committed script is changed. One sequence must build an empty database and convert a full one: the tests build theirs from it. The CSV export is no way to carry the data over: it writes label names without their projects and leaves out the account and the layout.

If a rehearsal shows that a table must change shape under its own name, the old one is renamed (`Legacy_...`) inside the transaction, the new one made and filled from it, and the old one dropped by a later script. A fresh database is the last resort.

## Services and components

Split by what a class answers for, as each step comes to its area. Files are grouped in folders, Items, Projects, Cards, Search and Users, and each project keeps its one namespace: items and projects need each other, and NDepend reports namespaces that do. In the web project only what several pages share stays in `Components/Shared`.

| Class | Answers for |
|---|---|
| `ItemQueries` | `ItemSummary` for a row and `ItemDetails` for the dialog, with the signed-in user's star and rights said outright |
| `ItemService` | Capturing an item and changing what all its projects share; says how a change ended |
| `ItemPlacementService` | The inbox, owner and label rules for a move, a removal, a deleted project and the import |
| `BoardQueries` | The visible projects, the ids of the items on each card and one summary for each item |
| `CardArrangementService` | Loading, checking, moving and resetting a user's arrangements, apart from changing a project |

- What a user may do in one project is kept apart from whether the user may change the item itself.
- A board with many projects and long notes is measured before anything is cached or a preview of the notes stored. The whole Markdown stays at hand for the dialog and for copying the selected rows.
- A service checks access again on every change, whatever the page believed.

## Later: live pages

R19 makes a page able to take a change it is told of. Telling it of a change made in another tab, by somebody else or on another instance keeps a plan of its own, written when sharing is missed live or when M4 reaches webhooks, whichever comes first. That plan has to settle:

- **Who is told.** Everybody with a page open who sees the project. Either each change finds out the project's members, a query more for every change, or the pages are told which project changed and decide themselves.
- **One instance.** The news can go through the app's memory while Mortar runs as one instance; a second instance needs a message service behind the same class.

## For M4's plan

Agreed now, so that M3 does not build against it; built in M4.

- An item keeps [one external home](foundation.md#decisions) (D10). Mortar's notes are seen by the members who see the item and stay apart from the external description (A4).
- **Authority.** An editor of Shopping can change an item that is also in a private project linked to a repository. An edit goes out only with authority through the linked project, a background job keeps to that too, and the private project and what it is linked to stay hidden from that editor.
- **Fields.** Which changes of title and of done travel, and in which direction. The issue's description stays apart, changes are followed for each synced field, and stars, layouts and Mortar's notes never go out.
- **Lifecycle.** Deleting here, ignoring what comes later, disconnecting and closing there are four things. What a later import does with an item that was deleted here is settled, and an import run twice makes nothing twice.

The provider's tables and clients come with M4: import first, then push, then webhooks. M5 keeps the same edges for Azure DevOps.

## Where the merge departs from the feedback

Each is the assistant's proposal, for the maintainer to overrule.

- **The order.** The board and the cards come before the tables of placement, and the read models before them too (steps 3 to 6), so what was asked for is not sixth, and the change of tables stops at the queries.
- **A row version** in place of comparing the text as part of the write (R15), which the database does not do exactly.
- **Scripts that change the tables in place** (R20), with renaming and copying kept as the way out.
- **The caller set once at the edge**, into the scoped service, and not handed to every method (R12).
- **Two tabs that move cards**: the later one wins, with no question (R6).
- **The rules of sync** are a section for M4's plan here and no step of M3.
- **One namespace for each project**, with the folders.

## Not proposed

- **The owner as a row of `ProjectMembers`** (F2). `Projects.OwnerId` must stay, since items follow it, so the owner would be stored twice, and the database cannot make sure that every project has its owner's row: a missing one hides a project from its owner.
- **One filter behind every list** (F6). A project's page finds its items by the project's id and the search by its name, and two projects can have one name, so a page cannot simply become a search.
- **Projects, labels and views loaded once for a circuit** (F10). Nothing measured says the loading is slow, and a cache that is out of date is a worse fault than a few small queries.
- **One class for everything that is dragged** (F9). A card or an item dragged on the cards page lives as long as the page, a label dragged from the sidebar as long as the circuit, and step 4 rewrites the first anyway.
- **A new first script** in place of `001` to `007`: the databases that exist need the numbered scripts anyway, and there would be two histories to keep the same.
- **Tables for GitHub now.** They come with M4, when the first import shows what they must hold.
- **An order of one's own for the items in a project.** Not asked for: open first, then newest first, stays. If it is wanted it is one column in `ItemProjects`, at any time.
- **Moving a card by touch.** The browser's own drag does not work there, as today; the menu does.

## To find out while building

- The browser says how wide the window is only after the page has started, so the number of columns is not known at first. Proposed: the cards wait for it on the first page load, and the circuit remembers it afterwards. To be looked at on a slow connection.
- How an empty column and the zone at the end of a long column show while a card is dragged, and whether they are easy to hit. Nothing shows them while nothing is dragged.
- Where "Reset this arrangement" goes on a narrow screen.
- Whether EF Core maps the two keys of `ItemProject` that share `OwnerId`. If not, the script keeps them and the model maps the plain ones.
- Which labels an item shows on a card. Today it shows all it carries, those of its other projects too. Proposed: a card shows the labels put on in its own project, and a list across projects shows all, as now.
- "The owner or a member" written once in `Access` (F2), if EF Core translates one shared expression inside the rules for items and labels. Left as it is if not.

## Review so far

The findings come from reading the services, the components, the scripts and the tests; F15 was read in the code and not run in a browser. The keys of R13 and the comparison of R15 were tried on LocalDB. The checks of the steps, the conversion and EF Core's mapping of the new tables have still to be exercised.