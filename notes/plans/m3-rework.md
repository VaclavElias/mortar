# M3, cards you arrange and refactoring round 3

Merged 2026-12-25 from the plan of that day and the feedback on it, which this page takes in whole. The maintainer agreed the six directions below. A second review of the merged page is folded in as well, and the maintainer then said to go ahead. Steps 1, 2 and 3 are built, reviewed and committed (0.2.3.0 with `sql/008-item-version.sql`; 0.2.5.0, tests alone; 0.2.6.0, the board, no script), and so is step 3a, [the projects' layout](#the-projects-layout), asked for after step 3 and agreed the same day (0.2.7.0, no script). Step 4, the cards you arrange, is built, reviewed and committed too (0.2.8.0 with `sql/009-card-arrangements.sql`, which takes the two `Position` columns away, so the script and the new version go in together). Nothing else here is built. The two pages of feedback are deleted, by the maintainer, this page holding what they said. The masonry card wall stays dropped, by the maintainer's decision: cards that stay where they are put do what it was wanted for. The roadmap is [../now.md](../now.md).

## Goal

1. Every card stays where you put it: in which column, and where in the column. Each number of columns has its own arrangement, so on one screen each layout has.
2. One item in many projects holds together: its notes are not lost, each of its cards shows the same thing, and the database keeps the rules of sharing that only the services keep today.
3. The ground is ready for GitHub sync (M4): what an item can say, services that need no signed-in page, and pages that can take a change from elsewhere.

This is a rework in steps and not a rewrite. What stays: Blazor with interactive server rendering, Bootstrap 6, the four projects, to which step 3a added `Mortar.Core`, the services over `IDbContextFactory`, SQL Server, the hand-written numbered scripts and the tests on LocalDB; `Projects.OwnerId` as the one record of who owns a project, `Access` as the one place for who sees what, the inbox as a project, personal stars and the read-only demo. The data stays too: each script converts what is there.

## The test

The [About page](../../src/Mortar.Web/Components/Pages/About.razor) has the example. Put "Buy white paint" in Shopping and in Home DIY. Start typing another item on the Home DIY card, then tick the paint on the Shopping card. Both cards show it done at once, neither row moves and the half-typed text stays. A member of Shopping alone sees the tick and learns nothing of Home DIY.

## Agreed directions

| | Direction | Where it lands |
|---|---|---|
| A1 | An item's place in a project is an entity of its own, `ItemProject`, and a project's labels go on the item through it | R13, R14; step 6. The database then keeps S8 of [m6-sharing.md](m6-sharing.md#decisions), an item only in its owner's projects, and a label only on an item of its project. Who sees a private project (S9) stays with `Access` and the read models, and the way back to the inbox (S10) with the one operation that changes a placement |
| A2 | Pages read read models, and the services are split where their responsibilities differ | R17, R18; steps 3 and 5 |
| A3 | Two people who edit the same notes are warned, and the user's draft is kept | R8, R15, R16; step 1 |
| A4 | Mortar's notes stay apart from an external issue's description | [For M4's plan](#for-m4s-plan) |
| A5 | The ground for live updates is laid in M3 | R19; step 9. Delivery across tabs and users keeps a plan of its own, see [Later: live pages](#later-live-pages) |
| A6 | The maintainer's data is carried forward in a practical way; a fresh database is acceptable if it makes the redesign simpler | R20; [Converting the database](#converting-the-database) |

## What the review found

| | Finding | Where | Why it matters | What is done |
|---|---|---|---|---|
| F1 | The cards have one order, dealt left to right in code, so no card can be put in a column | `CardColumns.Deal`, `Projects.Position`, `ProjectMembers.Position` | The maintainer's request | Step 4, built |
| F2 | Who owns a project and who is a member are kept in two ways, so most access rules ask two questions | 16 conditions, most of them in `Access` | Each new rule must remember both | Left: `Projects.OwnerId` stays the one record, see [Not proposed](#not-proposed) |
| F3 | Saving an item writes its title and its notes together | `ItemService.UpdateAsync`, `ItemDialog.SaveTextAsync` | Somebody who changes the title with a dialog that was opened earlier puts the old notes back over newer ones | Step 1 |
| F4 | A change is heard only in the browser tab that made it, and only as a kind of change | `ChangeNotifier`, one per circuit | Members do not see each other's changes, and an issue that arrives from GitHub would not show | Step 9 within a page; delivery later |
| F5 | A service can work only for somebody who is signed in to a page | `CurrentUser` | A sync that runs in the background has nobody signed in, and the export endpoint already sets the signed-in user by hand | Step 5 |
| F6 | The page of a label, a project, the inbox, Starred and the archive each has a rule of its own, and the search has another for the same thing | the `Get` methods of `ItemService` that list a page, and `SearchQuery` | The two are kept the same by hand | Left, see [Not proposed](#not-proposed); step 8 gives a saved search its project by id |
| F7 | An item knows that it is done or archived, not when | `Items.IsDone`, `Items.IsArchived` | The archive cannot show the last archived first, and GitHub sends the time an issue was closed | Step 7 |
| F8 | An item cannot be deleted, only archived, though Q15 of [m1-items.md](m1-items.md#settled-questions) says it can | no method and no button | A wrong item stays for ever | Step 7 |
| F9 | A row of a list, an item on a card and the dialog each hold their own done tick, and three classes each remember what is dragged | `ItemRow`, `ProjectCard`, `ItemDialog`; `CardDrag`, `LabelDrag`, `ItemList` | A change is made two or three times | Step 3, built, for the tick (`DoneTick`) and the card's item (`CardItem`); the drags are left |
| F10 | The sidebar, the list, the cards and the dialog each load the projects, and most the labels or the views too | `GetProjectsAsync` is called from five components | Opening one item loads every project and label again | Left until it is measured, see [Not proposed](#not-proposed) |
| F11 | The dialog compares its text boxes with the item it loaded last. A star reloads the item and keeps the boxes | `ItemDialog.ReloadItemAsync`, `SaveTextAsync` | Notes changed in another tab then look like the user's own edit, and closing the dialog writes the old notes back, though the user never touched them | Step 1 |
| F12 | A change that finds nothing it may change returns as if it had worked | `ItemService.ChangeAsync`; the dialog's "Saved" | "Saved" shows for an item that is gone or that the user lost access to | Steps 1 and 5 |
| F13 | An item's projects and its labels are linked separately, so only the service keeps a label off an item outside the label's project, and an item out of another owner's projects | `ItemProjects`, `ItemLabels` in [001-initial.sql](../../sql/001-initial.sql) | One wrong query puts an item on somebody else's card | Step 6 |
| F14 | The inbox rule is applied in several places, and two people who each take an item out of one of its last two projects at the same moment leave it in no project | `ItemService.ChangeProjectsAsync`, `ProjectService.DeleteAsync`; the import places items itself | An item in no project shows on no page of its own | Step 6, with the row version of step 1 |
| F15 | The same item on two cards was two copies | `ProjectService.GetBoardAsync`, `ProjectCard.ToggleDoneAsync`, both gone with step 3 | A tick on one card did not show on the other until the cards loaded again: [the test](#the-test) failed | Step 3, built |
| F16 | What a page shows about the signed-in user rides on the entities | `Project.Role`, set by whichever service loaded the project; `Item.IsStarred`, right only when the item was loaded with that user's star | An item or a project loaded another way says the wrong thing, without an error | Step 5 |
| F17 | The same change made twice at the same moment ends the second one with an error of the database: a label put on an item, a label dragged on that its project has not yet, an item added to a project. A star given twice is caught and is the pattern | `ItemService.SetLabelAsync`, `AddLabelByNameAsync`, `ChangeProjectsAsync` | Two members or two tabs in the same moment. Nothing is lost, and the second change fails where it should do nothing. Made to happen in step 2's tests; what the page then shows was not looked at | Step 6, and no sooner, by the maintainer's word of 2026-12-25 |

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
| R6 | An arrangement is one row of `CardArrangements` (user, view, number of columns, when it was changed) with the columns as JSON: `[[1,7],[3],[],[9]]`. The **default order** is one more row, for "All" and with no number of columns, holding one list: the script writes the order the cards have today into it, nothing overwrites it, and R4 starts from it until something is arranged. A move is applied to the arrangement as it is stored at that moment and not written from the page's copy; a move whose card or place is gone does nothing. Unique keys allow one row for a user, a view and a number of columns, "All" included, and one default order for a user. Of two arrangements changed at the same time, the one with the higher id counts as changed last | Nothing searches in an arrangement. Two screens of different widths do not overwrite each other. Two tabs of one width both move their card, the later move last, and a tab that is out of date does not undo the moves made since. Two tabs that each make the first move end in the one row |
| R7 | A card dropped on another takes its place, and that card and those below it move down. Every column ends in a zone that takes a drop, which is all there is of an empty column. The card's menu has Move up, down, left and right, for a touch screen and the keyboard; left and right keep the card's height in the next column, or go to its end when it is shorter. "Reset this arrangement" forgets the one shown, and R4 makes one again; it is within reach on a narrow screen too, where the Layout menu is hidden today. A half-typed add box is kept by the page, by project, so it stays when its card changes column or the window its width | Where on a card the pointer is cannot be known without a script; which card it is over can. Every drag keeps a menu that does the same |

### Editing

| | Decision | Why |
|---|---|---|
| R8 | The dialog knows what the user edited: an `ItemDraft` keeps, for the title and for the notes separately, the text as it was loaded and the text as it is now. Only an edited field is saved, and only while the stored text is still what was loaded; where both changed, the user sees both and chooses. See [Editing without losing text](#editing-without-losing-text) | F3, F11. This is a rule for editing in Mortar; D12 of [foundation.md](foundation.md#decisions) is about sync |
| R15 | `Items` gets a row version, `Items.Version` (`rowversion`). The write that depends on what it read checks it, and no other does. A save of the text loads the item, compares the stored text with the draft's original in code, and writes only while the row has the version it read and the user may still change the item; when not, it starts again, a few times at most. A change of placements (step 6) updates its item in the same way, in the transaction that changes the placements. It is not EF Core's concurrency token | Compared by the database, "Buy paint" equals "buy PAINT  " in the default collation (tried), so a change of capitals or of spaces at the end would pass unseen. With EF Core's token every tick and every label would be refused after any other write and have to be tried again, though none of them depends on what it read: as it is, a tick and a save of the notes both go through, in either order. Removing a placement does not touch the item's row by itself, so the placement change must (F14) |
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
| R12 | Who the caller is is settled at the edge: a page, an endpoint or a trusted job says it once, into the scoped `CurrentUser`, and the services keep asking that. Each background job has a scope of its own. The demo's guard and `Access` hold on every path. A job for one connection is limited to its linked project, when M4 brings one | F5. Handing the caller to every method would touch every call and let a component hand over the wrong one |
| R17 | Pages read read models and not entities: `ItemSummary` for a row, `ItemDetails` for the dialog, and the board's own. Each says the signed-in user's star and what the user may do, in a project and to the item, separately. The services are split by what they answer for, see [Services and components](#services-and-components) | F16, and with R13 an item's projects and labels are no longer two plain lists |
| R18 | The board holds each item once: the visible projects, the ids of the items on each card and one summary for each item, with one title and one done state. A tick returns the item's state as it was stored, and that is what is applied, by the item's id, so that the same result applied twice changes nothing; every card that shows the item is drawn again in place. A card shows the labels put on the item in its own project, looked up by project and item, as is whether the user may label there; a list across projects shows every label the user sees | F15, [the test](#the-test). Step 9 brings a result a second time, as a notification |
| R19 | `ChangeNotifier` says what changed, down to the items, within the circuit. A page updates a tick and a count in place; a new item waits behind a "New items" line while somebody is typing or dragging; an open draft is protected, and what the user sees is checked again when access changes | F4. The pages are then ready for news from elsewhere, whoever delivers it |

### Search and the database

| | Decision | Why |
|---|---|---|
| R11 | A saved search is a name and the text of the search box, kept from the search page and listed in a section of its own in the sidebar. One that is started from a project's page can keep that project too, by its id: it stays in that project through a rename, says that it is not available when the project is deleted or access is lost, and searches everywhere only once the user takes the project off, never by itself. The id travels apart from the words, in the address too (`/search?projectId=42&q=login`), the list's key has both, and the project's name is read from the id; `project:website` typed by hand stays a search by name. A project's scope leaves the archived items out unless `in:archive` is asked for, as its page does. It replaces "saved views: a filter with a layout" of the first roadmap | The search has filters already, so nothing new has to be learnt. `project:website` finds by name, and two projects can be called Website (F6). A card view stays what it is, a set of projects |
| R20 | The database is converted by numbered scripts that change it in place, each one transaction that checks what it did and stops on a mismatch. A table whose rows are copied into a new one is kept until a later script. See [Converting the database](#converting-the-database) | No table of this design changes shape under its own name. Renaming the old tables and copying from them, as the maintainer suggested, or a fresh database, stay open if the rehearsal shows that one of them is simpler |

## Steps

Each is left for review by itself, and the check says what it has to prove. A step with a script needs the script run and the new version started together where the script takes something away. Script numbers are given when a step is built.

| Step | Work | Findings and decisions | Script | Check |
|---|---|---|---|---|
| 1 | **Protect edits.** Built and committed. `ItemDraft`, one save at a time, the row version, and the outcomes of the dialog's saves | F3, F11, F12; R8, R15, R16 | `008-item-version.sql` adds `Items.Version`. It takes nothing away: the version before keeps running after it | Two tabs; a star while editing; the same notes changed in both; access lost; Save, close and Back. What was run is under [Review so far](#review-so-far) |
| 2 | **Upgrade and concurrency tests.** Built and committed. `UpgradeTests` builds a database at version 7 from the scripts, fills it by SQL (`version-7-data.sql`), runs the later scripts, compares every row before and after (`DatabaseSnapshot`) and reads and changes what came out through the services. Two changes at the same moment are `BeforeCommand`, which came with step 1 and was tried here on the other changes of an item (F17) | R20 | None | An empty database still builds; each later script brings its own conversion test. What was run is under [Review so far](#review-so-far) |
| 3 | **The board.** Built and committed. `BoardQueries` as the first read model, the board's state by item id, `CardItem`, one `DoneTick` with what it does after the demo's refused tick, and the add boxes' text kept by the page | F9, F15; R17, R18 | None | [The test](#the-test), with neither row moving. What was run is under [Review so far](#review-so-far) |
| 3a | **The projects' layout.** Built and committed. `Mortar.Core` for what needs no database, folders by area in it and in `Mortar.Services`, moves alone. Added after step 3, by the maintainer's word | [The projects' layout](#the-projects-layout) | None | The build, every test and the app behave as before. What was run is under [Review so far](#review-so-far) |
| 4 | **Arrange the cards.** Built and committed. `CardArrangementService`; `CardDrag` is rewritten, since a drop now has a column and a place; "Move earlier" and "Move later" give way to the four moves. Placing the cards is plain code in `Mortar.Core` (`CardPlaces`, `ArrangedColumns`, `CardMoves`), tested without a database. The demo's order is the order of `DemoContent` | F1; R1 to R7 | `009-card-arrangements.sql` adds `CardArrangements` with each user's default order and drops both `Position` columns: the version before cannot run after it | Different widths, views, empty columns, reset, two tabs at one width, the add boxes' text. What was run is under [Review so far](#review-so-far) |
| 5 | **Queries, changes and the caller.** `ItemQueries` with `ItemSummary` and `ItemDetails` for the lists and the dialog, the outcomes for every change, the caller set at the edge | F5, F12, F16; R12, R16, R17 | None | Owner, editor, viewer, demo and export behave as before |
| 6 | **Placements and a project's labels.** `ItemProject`, `ItemProjectLabels`, the owner's keys, `ItemPlacementService` | F13, F14, F17; R13, R14 | Adds the keys and `ItemProjectLabels`, copies `ItemLabels` into it and leaves `ItemLabels` | Links that do not match are refused; the last two placements removed at the same moment; the same label and the same project given twice at the same moment; a project deleted; hidden projects counted |
| 7 | **Times and deleting** | F7, F8; R9, R10 | Adds the two times, drops the two bits and `ItemLabels` | Repeated commands, the archive's order, rows of several owners selected, account deletion, the demo, a CSV round trip |
| 8 | **Saved searches**, then the project kept by id | F6; R11 | Adds `SavedSearches` | Two projects of one name, a rename, access taken away |
| 9 | **Changes heard in place** | F4; R19 | None | Notifications made up for the purpose: an edit, a new item while typing and while dragging, a draft open, access taken away |
| 10 | **The instructions, and a look at the whole.** `.github/copilot-instructions.md` has grown to about 10,000 words, which every session reads. Cut to the conventions and the links, the reasons moved beside the code they explain | | None | Nothing a session needs is lost |

Step 1 is first because notes can be lost until it is done. Steps 3 and 4 bring what was asked for, and the cards are built once, on the board's new state. Step 5 comes before step 6 so that the change of tables reaches the queries and the services and not every component. Step 10 depends on no other step and can move earlier: the sooner it is done, the less every later session reads.

### More to prove, from the second review

A test of two changes at the same moment pauses one between its read and its write, lets the other commit and lets the first go on. Two tasks started together can pass without ever meeting.

| Step | Also |
|---|---|
| 1 | Proved, see [Review so far](#review-so-far). A tick against a save of the notes, in both orders: both are stored. "Replace with mine" replaces the text the user was shown, and a third edit that came meanwhile is shown first. Access taken away after the save has read the item: nothing is written and the stored text is not handed back. Escape and a click beside the dialog, which close it before the save has answered |
| 2 | Writes between the releases: after step 6's script a label is put on and a converted one taken off, step 7's script runs, and both changes are still there. One wrong old assignment makes step 6's script fail and leaves the data and `SchemaVersions` as they were |
| 3 | Proved in tests, see [Review so far](#review-so-far). A member of both projects sees a blue "urgent" on the Shopping card and a red one on Home DIY. The paint counts once under "urgent" in the sidebar while it is open and not at all once ticked. With Home DIY taken away the paint stays, with the blue badge alone; looked at after a reload, until changes are delivered across circuits |
| 4 | Proved in tests, see [Review so far](#review-so-far). The first move made from two tabs before a row exists: one row, with both moves. Before the two `Position` columns go, each user's exact sequence is compared with the order of the board before: the inbox, the shared projects and equal positions included, by the script itself and by its test |
| 5 | `ReadOnlyUserTests` finds the changing methods on a fixed list of services: every new service that changes something joins it, and its snapshot grows with arrangements, placements, labels on placements and saved searches. Nobody set as the caller, and two callers one after the other |
| 6 | The new version and the script go in together although `ItemLabels` stays: the version before writes no `ItemProjects.OwnerId` and puts labels in the old table. The old version is stopped before the copy, the triples of item, project and label are compared both ways, and once the new version writes, the old table is no way back. The three races of [Changes at the same moment](#changes-at-the-same-moment) |
| 7 | The version before is retired before `ItemLabels` goes. Script 001's `IX_Items_OwnerId_IsArchived` and the defaults of the two bits go with them, and the index is made again for `ArchivedAt`. Deleting a view takes its arrangements; deleting one's data takes arrangements and saved searches and leaves the memberships; the demo is rebuilt with them |
| 8 | Two searches with the same words in two projects called Website, one renamed, then deleted: its search says that it is not available until the project is taken off |

## Editing without losing text

R8, R15 and R16 as step 1 built them.

- **The draft.** `ItemDraft` holds the title and the notes as a `DraftText` each: the text the edit began from, the text in the box, and the stored text when the two are in conflict. A reload, as after a star, brings a text the user has not touched up to date, and keeps both texts of one the user has. A title is trimmed, and an emptied one goes back to what it was.
- **Saving.** `ItemService.SaveTextAsync` takes an `ItemTextEdit`, for each text where the edit began and what it is now, and answers with an `ItemTextResult`: how it ended and the texts that are stored. A text that was not edited is left alone, so a title changed in one tab and notes changed in another both go through; one that is stored already is not written again; one whose stored text is still where the edit began is written; any other is a conflict and is not written, and does not hold the other text back. The texts are compared in code, letter by letter, and the write names the row version it read (`ItemTextWriter`): when the row changed meanwhile, by a tick for one, the save reads again, three writes at most. If the row changed under every one of them nothing is written and the answer is `Unchanged`, so the draft is still an edit and goes with the next save.
- **A conflict.** `TextConflict` shows the stored text beside the user's own, which stays in its box. "Replace with mine" makes the text that was shown the one the edit begins from, so it replaces that text and no other: a third text that came meanwhile is shown first. "Use the stored notes" gives the user's up, and "Copy mine" copies it.
- **One at a time.** A save and a reload wait for the one before, in the dialog's own queue: leaving a box, "Save", a star, closing and Back cannot overtake each other, and what is typed during a save is in the next one.
- **Gone.** An item that is gone and one the user may no longer change are both `Unavailable`, and no stored text comes back with that answer. The dialog stays, says so and offers to copy the notes.
- **Leaving.** Escape, a click beside the dialog and Back close it before the save has answered. A draft that still has an edit then is kept for the circuit by `UnsavedDrafts`, and `DraftBar`, a strip above every page, offers to open the item, which takes the draft up again with the choice, to copy the notes, or to discard the draft, which is asked about first. What the demo's user typed is not kept. The strip's dialog is not the page's, so the page under it hears `DataChange.ItemsElsewhere` when it closes and loads again.

Open: the kept draft lives as long as the circuit, so a page that is loaded anew has lost it. Whether it should outlive that, in the browser's storage for one, waits on how the strip does in use.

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

The second review mapped the two tables in a model of EF Core 11.0.1 by itself, with `HasForeignKey` and `HasPrincipalKey` written out: both keys that share `OwnerId` and both that share `ProjectId` were accepted, with no shadow properties, and new rows got their keys through an item, a project, a label and both links. It read the SQL and the tracked state and saved nothing to a database, so step 6 starts with the whole mapping and runs it against the scripts.

### Changes at the same moment

The keys keep an item with its owner and a label with its project. They do not keep an item in a project, and removing a tracked placement leaves the item's own row untouched (seen in the second review's model), so the row version of R15 moves only when the operation writes to the item.

| Two changes | What must come out | How |
|---|---|---|
| Shopping and Home DIY, the item's last two projects, are taken off it at once | The item is in its owner's inbox, once | Every real change of placements updates its item under the version it read, in the same transaction. The one that loses loads every placement again, those its user does not see too, and takes its project off again. Tested with a clock that stands still, so that nothing rests on `UpdatedAt` changing |
| A project is deleted while an item is captured in it or moved to it | The addition is refused, or the new item is in its rightful place afterwards | Additions to a project wait for its deletion and the deletion for them, from the first read of the project's placements to the commit. The versions of the items read at the start say nothing of one that comes later |
| A label is deleted while somebody puts it on an item | The label and its uses go together, or both stay | One transaction in `LabelService` around the uses and the label |
| The same label is put on an item twice, or the item is added to the same project twice (F17) | It is there once, and the second change does nothing | The second finds the row there when it writes and takes that for done, as a star given twice does today |

The maintainer's word on these, of 2026-12-25: F17 can wait for step 6, and the last update wins. It was written "the list update should win", and the maintainer confirmed the same day that the last one was meant. It fits the table: where two changes meet, the later one is applied to what is stored by then and nothing is refused with a question, so the same label or project given twice is there once, and two removals each take effect.

Step 2 made the first of these and the last happen on today's code, with `BeforeCommand`: the item whose last two projects are taken off at once is left in no project, as F14 says, and the second label and the second project fail. Their tests come with step 6, written against what it builds. `BeforeCommand` awaits the second change before the first one writes, so a second change that must wait for the first, as an addition waits for a project's deletion, is started there and awaited only after the first has committed. The clock that stands still is a `TimeProvider` handed to the services of a test, which `DatabaseFixture` does not take yet.

## Converting the database

R20. One real user, the maintainer, and the hosted database.

1. **Rehearse.** Step 2's test, `UpgradeTests`, builds a database at version 7 and fills it from `version-7-data.sql`: two users with different orders of their cards, an item in a private and in a shared project, labels of one name in both, stars, views and archived items. Each script is also run against a copy of the real data before it is handed over.
2. **Before the real run.** Writes are paused and a backup that can be restored is taken.
3. **Each script** is one transaction with `SchemaVersions` written in it, names its columns in every `INSERT ... SELECT`, and keeps the ids. Sign-in records and Data Protection keys are not touched; the demo can be rebuilt.
4. **The relationships.** `ItemLabels.LabelId` joined to `Labels.Id` gives the project of each label on an item: a label put on in Home DIY stays there even when Shopping has one of the same name. A label whose project does not hold the item, or owners that do not match, stop the script. Each user's default order is built from both `Projects.Position` and `ProjectMembers.Position` before either goes.
5. **Checks inside the transaction.** The counts both ways, who is in the inbox, the labels, what members see, stars, views, settings and the order of the cards. A mismatch rolls everything back.
6. **Afterwards.** Sign in and add an item before writes are let in again. If that fails, the backup and the version before go back together. A table that was copied from is dropped by a later script, once the copy has been lived with.

The numbered history stays, and no committed script is changed. One sequence must build an empty database and convert a full one: the tests build theirs from it. The CSV export is no way to carry the data over: it writes label names without their projects and leaves out the account and the layout.

If a rehearsal shows that a table must change shape under its own name, the old one is renamed (`Legacy_...`) inside the transaction, the new one made and filled from it, and the old one dropped by a later script. A fresh database is the last resort.

## Services and components

Split by what a class answers for, as each step comes to its area. Files are grouped in folders by area, and each project keeps its one namespace: items and projects need each other, and NDepend reports namespaces that do. NDepend also reports a namespace whose files are in several directories (ND2105), which is suppressed for `Mortar.Core` and `Mortar.Services`; the maintainer confirmed on 2026-12-25: several folders, one namespace. In the web project only what several pages share stays in `Components/Shared`.

| Class | Answers for |
|---|---|
| `ItemQueries` | `ItemSummary` for a row and `ItemDetails` for the dialog, with the signed-in user's star and rights said outright |
| `ItemService` | Capturing an item and changing what all its projects share; says how a change ended |
| `ItemPlacementService` | The inbox, owner and label rules for a move, a removal, a deleted project and the import |
| `BoardQueries` | The visible projects, the ids of the items on each card and one summary for each item. Built in step 3 |
| `CardArrangementService` | Moving a card and resetting an arrangement, apart from changing a project; `BoardQueries` reads the arrangements with the board. Built in step 4 |

- What a user may do in one project is kept apart from whether the user may change the item itself.
- A board with many projects and long notes is measured before anything is cached or a preview of the notes stored. The whole Markdown stays at hand for the dialog and for copying the selected rows.
- A service checks access again on every change, whatever the page believed.
- Each new record that is a user's own, an arrangement or a saved search, is added to `UserData` and to the account's tests. In the web project files move to their folders a few at a time, and a page keeps the `[Authorize]` it has from `Pages/_Imports.razor`.

### The projects' layout

Asked for by the maintainer after step 3, proposed and agreed on 2026-12-25, and built as step 3a. The question was whether `Mortar.Services`, which held more than services, should have folders by kind, `Dtos` beside `Services`, and whether Mortar should follow the onion architecture with a library such as `Mortar.Core`.

- **`Mortar.Core`, for what needs neither the database nor the host.** It references `Mortar.Domain` alone and holds what a page is handed or hands back: the read models (`Board`, later `ItemSummary` and `ItemDetails`), the results of a change, the draft of an item's text, the rules of text and `ChangeNotifier`. `Mortar.Services` references it and keeps the services, the queries, `Access` and the internal helpers that only a service uses, so it holds what its name says and needs no folder of DTOs. The compiler now keeps the database out of the rules, which a convention did before.
- **Folders by area, not by kind,** in both projects: Cards, Items, Projects, Search and Users, with Demo in the services. A folder by kind would leave half the files with no kind: `Access` and `CapturedText` are neither a service nor a DTO.
- **Not the whole onion.** In the onion a service would not know EF Core: the data would sit behind interfaces that `Mortar.Infrastructure` implements. Mortar's services are queries, put together from `Access`, with the row version and the JSON column, so such interfaces would either hand EF Core's types through or repeat each query as a method: a layer with no rule in it, which the instruction file rules out. What the onion is for is kept where it costs little: every reference points inwards, `Mortar.Domain` and `Mortar.Core` know nothing of the database, and the interface of an external system (M4) is written in `Mortar.Core` and implemented in `Mortar.Infrastructure`, which gets its reference to `Mortar.Core` then.
- **What a type needs decides where it goes,** and a type that was half and half is two. `SearchQuery` reads the text of a search in `Mortar.Core`, and `ItemSearch` applies it to a query in `Mortar.Services`; `OpenCounts` is the record, and `OpenCountsReader` fills it. Step 5, which makes `ItemQueries`, can take both helpers in.
- **The names stay,** by the maintainer's decision of 2026-12-25, who had asked whether everything in `Mortar.Services` that touches the database should end in `Service`. `Service` is for a class a page is given and that changes something, `Queries` for one it is given that only reads, so that `ItemQueries` and `ItemService` can stand side by side in step 5, and a static helper that nobody is given has no suffix (`Access`, `UserData`, `ItemTextWriter`). Nothing was renamed.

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
- **Two tabs that move cards**: no question is asked; each move is applied to the arrangement as it is stored (R6).
- **The rules of sync** are a section for M4's plan here and no step of M3.
- **One namespace for each project**, with the folders. Step 3 began it, with a suppression of NDepend's ND2105, and the maintainer confirmed it on 2026-12-25.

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

- The browser says how wide the window is only after the page has started. Built in step 4: a view with nothing arranged shows its cards at once, as before, and one with an arrangement shows the spinner until the width is known. Still to be looked at on a slow connection, where that wait is longest.
- Whether the zone at the end of a column is easy to hit with a real pointer, on a long column above all. Built in step 4 as a dashed box under every column, shown only while a card is dragged.
- How additions to a project and its deletion wait for each other (step 6): a lock on the project's row for the length of the transaction is the first thing to try.
- "The owner or a member" written once in `Access` (F2), if EF Core translates one shared expression inside the rules for items and labels. Left as it is if not.

## Review so far

The findings come from reading the services, the components, the scripts and the tests; F15 was read in the code, and seen gone in a browser with step 3. The keys of R13 and the comparison of R15 were tried on LocalDB. The checks of steps 5 to 10, the conversion of steps 6 and 7 and EF Core's mapping of their new tables have still to be exercised.

### Step 1, on 2026-12-25

- **Build and tests.** No warnings; 308 tests pass, 22 of them new. `ItemDraftTests` checks the draft without a database. `ItemTextTests` checks the save against LocalDB, and its races are made to happen: `BeforeCommand`, an interceptor of the tests, runs the second change just before the first one's `UPDATE` is sent. A tick between a save's read and its write, and a save between a tick's read and its write: both stored. Access taken away after the save has read the item: nothing written, no text handed back. A row that changes under every write: left alone after three, the edit still standing. "Replace with mine" with a third edit meanwhile: shown first. A capital and a space at the end count as a change.
- **NDepend.** The accepted ND1407 on `Mortar.Domain` alone. `ItemTextWriter` is suppressed for ND1803 with its reason.
- **The script.** `008-item-version.sql` run on a database at version 7 that held items: each got a version, a second run is refused, and an insert and an update written as the version before writes them still work.
- **In the browser,** on a database made for it, two tabs of one user: a title changed in one and notes in the other both stayed; a conflict in the notes and in the title, with each of the three ways out; a star during a conflict; Escape and Back with a conflict, the strip, opening the item from it, discarding; the row under the strip's dialog loading again; an item deleted under an open dialog; the demo's user, who gets the refusal and no strip; the dialog and the strip in the dark mode.
- **Not run.** A click beside the dialog by itself: it raises the same close event as Escape. Access taken away from a member, in a browser: the test covers it, and the dialog was seen with an item that was deleted. A narrow screen, and Firefox.

### Step 2, on 2026-12-25

Tests alone: nothing of the application changed, and there is no script.

- **Build and tests.** No warnings; 316 tests pass, 8 of them new: seven in `UpgradeTests` and one in `ItemServiceTests`. NDepend shows the accepted ND1407 alone. No test database was left behind.
- **The data.** `version-7-data.sql` is written as the application of version 7 wrote: Ann and Ben, each with the cards in an order of their own, Ben an editor of one of Ann's projects and a viewer of another; the paint in both shared projects with the "urgent" of each, added by Ben and so Ann's; an item in a shared and in a private project; stars of both; done and archived items; three views, one holding a shared project; settings that are the empty object and settings that name some values; a login each, an invitation and a Data Protection key.
- **What the tests say.** After every later script each row that was there is there as it was, in every table and column that both versions have, a row's version apart; every script is recorded. The owner and the member each find through the services what they had: the order of the cards, the items and their labels, the stars, the archive, the counts, the views and the settings, and the member nothing of the private project. An editor saves the notes of a converted item and adds one, and the owner deletes a project. Script 008 gives every item a version of its own, and an item added and one ticked as version 7 writes them still go in. A script that fails leaves the data and `SchemaVersions` as they were. A script run a second time is refused and changes nothing.
- **Seen to fail.** A script 009 made up for it, in the build's output and never in `sql/`, deleted a star, renamed a label and dropped a column and a table: the comparison named all four, and the tests through the services failed when the column was one they read. Without a guard its second run was not refused, and the test said so; with one, the tests took it in by its number with no change to them.
- **Two changes at the same moment, on today's code.** Tried with `BeforeCommand` in tests that were not kept. A star given twice: one star and no error, which stays as a test. A label put on twice, a dragged label made twice and an item added to a project twice: the second fails, F17. The last two projects taken off at once: the item is in no project, as F14 says.
- **Not run.** A browser, there being nothing to see. A copy of the real data: script 008, the only later one, was the maintainer's to run with step 1.

### Step 3, on 2026-12-25

No script. With it, outside the plan and by the maintainer's word: `ItemListBar` and the members page copy through `CopyButton`, which got an icon (`HasIcon`) and a tooltip (`Title`).

- **What was built.** `Mortar.Services/Cards`: `BoardQueries.GetAsync` reads the cards page as a `Board`, each item once by id (`BoardItem`, with `CanChange`, the right to the item itself) and the cards (`BoardCard`: the user's role in the project, the ids of its items in their order, and for each item the labels of that project alone). `ProjectService.GetBoardAsync` is gone. `ItemService.SetDoneAsync` for one item answers with an `ItemDoneResult`: how it ended and what is stored. `DoneTick` is the one round box, in a row, on a card and in the dialog; it asks for what the box shows, and draws itself again when the answer holds no stored state. `Board.Apply` takes the answer by the item's id, so every card that shows the item has it, no row moves and the same answer twice changes nothing. `CardItem` is an item on a card; `CardAddBoxes`, held by the page, keeps which add boxes are open and their text, by project.
- **Build and tests.** No warnings; 326 tests pass, 10 of them new and 2 moved to `BoardQueriesTests`. `BoardTests`, without a database: a tick on every card and no row moved, the same answer twice, an answer with no stored state or for an item the board does not hold, an item ticked elsewhere, the cards before and after one, each card's own labels. `BoardQueriesTests`: the paint once on the board, on both cards, with the "urgent" of each, counted once under "urgent" while open and not at all once ticked; a tick says how it ended and what is stored, for a read-only user, somebody else's item, an item already ticked and one that is gone too, and only a tick that stored something is said to what counts items. `SharingTests`: a member of Shopping alone sees the tick and learns nothing of Home DIY, neither the card nor its label; a member of both sees the blue badge on one card and the red on the other, and taken out of Home DIY keeps the paint with the blue badge alone. `UpgradeTests` read the converted database through the board.
- **NDepend.** The accepted ND1407 on `Mortar.Domain` alone, after three issues it reported were met: a constructor of `Cards` with eight parameters (ND1004), `ItemService` over 200 statements (ND1000) and the namespace `Mortar.Services` in two directories (ND2105).
- **In the browser,** on a database made for it and dropped afterwards, as one user who owns both projects. [The test](#the-test): with "Sandpap" typed in Home DIY's add box, the paint ticked on the Shopping card showed done on both cards at once, no row moved and the text stayed; the sidebar's "urgent" went from 1 to nothing and both projects' counts down by one; unticked on the Home DIY card, both cards and the counts went back. With label names shown, the paint had a blue "urgent" on Shopping and a red one on Home DIY. The add box kept its text when its card changed column, at three widths, and through every move below. An item dragged to another card, a card dragged onto another, "Move earlier" from the menu, a label dragged from the sidebar onto a card's item: each done, the highlights taken off. The dialog's tick, then both cards after it closed. A row's tick by a click and by the key D, in place. The demo's user: the tick drawn again unticked, the refusal shown, no error strip, the add buttons disabled. The cards in the dark mode and at a phone's width. Both copy buttons with their icon.
- **Not run.** A member of Shopping alone in a browser: only the local user and the demo's can be signed in there, so the tests carry it. A real pointer for the drags, which were made with the browser's drag events sent by script, so what follows the pointer and the highlight under it were not seen. The labels beside the title and as dots. A tick that a viewer may not make, in a browser. Copying itself: the browser used for the check refuses the clipboard to every page, so both buttons said "Could not copy" and "Copied" was not seen. Firefox and a touch screen.
- **Departures from the plan's wording.** The card a thing is dropped on moves it, and the page has no `DropAsync` left, which keeps the page's constructor at seven services. The open counts' query moved from `ItemService` to `OpenCounts.CountAsync`, unchanged. ND2105 is suppressed for the namespace `Mortar.Services`, so that the folders can come with one namespace. `ProjectCard.razor.css` became `CardItem.razor.css`, its four rules unchanged, since they style the item.
- **For the maintainer to know.** An item's tick and archive button follow the right to the item, not to the card: an item that is also in a project the user edits can be ticked on a card the user only looks at, as it could in a list. The dialog's tick, where it is disabled, now says "Shared with you to look at", as the row's does.
- **The maintainer's review,** the same day: tested, working, committed. The folders with one namespace, the stylesheet that moved and the tick on a card that is only looked at are taken as they are.

### Step 3a, on 2026-12-25

Moves alone: there is no script, and nothing a user sees changes.

- **What moved.** 24 files of `Mortar.Services` to the new `Mortar.Core`, with the namespace `Mortar.Core`, into the folders Cards, Items, Projects, Search and Users; `ChangeNotifier`, `DataChange` and `ChangeOutcome` are at its root. 19 files of `Mortar.Services` into the folders Demo, Items, Projects and Users, beside Cards, with nothing in them changed but one line of `ItemService`; `Access`, `RequiredText`, `DatabaseErrors` and the registration stay at the root. Seven test files that need no database to `tests/Mortar.Tests/Core`.
- **What changed in a file.** The namespace line of the files that went to `Mortar.Core` and of the seven tests. `SearchQuery.ApplyTo` became `ItemSearch.ApplyTo`, an extension in `Mortar.Services`, so its caller reads as before; `OpenCounts.CountAsync` became `OpenCountsReader.CountAsync`, the one line of `ItemService`. Two comments in `Mortar.Core` name a service as code. `Mortar.Core` is a global using of the services, the web project and the tests, and Markdig is its package now. It lets `Mortar.Services` and the tests see its internal members, so `ChangeNotifier.Notify` is still a service's alone.
- **Fewer files than proposed,** 24 and not 30. The internal helpers that only a service uses stayed with the services though they need no database (`Csv`, `RequiredText`, `DemoContent`, `InboxProject`, `DefaultLabels`), as the proposal said of such helpers, and `MortarPrincipal` and `DemoOptions` stayed because they belong to the host.
- **Build and tests.** No warnings; 326 tests pass, as many as before, none changed but for the namespace of seven.
- **NDepend.** The accepted ND1407 on `Mortar.Domain` alone, and none on `Mortar.Core`. Three reports were suppressed with their reasons: the cohesion of `Mortar.Core` as an assembly and as a namespace (ND1405, ND1406), its types being used by the other projects and not by each other, and `OpenCountsReader` as a type with one user (ND1803). ND2105 is suppressed for `Mortar.Core` as for the services. The suppressions of `ExternalLogin`, `SearchPattern` and `SearchQuery` name their new assembly.
- **In the browser,** on a database made for it and dropped afterwards. The app started and built the demo; the local user signed in and got the inbox with its labels; an item typed with a checklist and one without; the sidebar's count; a tick in a row and on a card; the dialog with its notes shown, edited and saved with Ctrl+Enter; a search with `in:inbox` and one with `label:`; the cards page; the demo's cards. The browser's console had no error. The server logged one, an antiforgery cookie the browser had kept from an earlier check's database, whose keys were dropped with it.
- **Not run.** Sharing, the import and the export, the account page and a narrow screen in a browser: nothing of them changed but where their files are, and the tests carry them. The deployment: the workflow publishes the web project, which takes the new project in through its reference, and it was not run. Visual Studio, where the solution now has a fifth project.
- **The maintainer's review,** the same day: committed, and step 4 asked for.

### Step 4, on 2026-12-25

Version 0.2.8.0, with `sql/009-card-arrangements.sql`. The script drops `Projects.Position` and `ProjectMembers.Position`, which the version before reads and writes: the old application is stopped, the script run and the new version started together.

- **What was built.** `CardArrangements` holds a row for a user, a view or all the cards, and a number of columns, with the columns as JSON, and one more row for the default order (R6). In `Mortar.Core`, with no database: `ArrangedColumns` reads and writes the JSON, reads columns across and deals a list into columns; `CardMoves` is the four ways a card moves; `CardPlaces` sets the cards of a view out for a number of columns by R4 and R5. `BoardQueries` hands the board its `CardPlaces`, so `Board.ColumnsFor(n)` gives the columns of any width from one load; `CardArrangementService` moves a card onto another, to the end of a column or one step in a direction, and resets an arrangement. Both read the cards through `ShownCards`, so a move is applied to exactly what the board shows. On the page, `CardGrid` draws the columns it is given, and while a card is dragged every column ends in a dashed box that takes a drop; a card's menu has Move up, down, left and right, each disabled at its edge; the inbox is dragged and moved like any card; "Reset this arrangement" is in the Layout menu, which shows at every width now, with the layouts themselves hidden below `md` as before. `Projects.Position`, `ProjectMembers.Position`, `ProjectService.MoveAsync`, `Board.Before` and `After`, the position helpers of `Access` and `CardColumns.Deal` are gone. The About page names where the cards are put among what Mortar keeps.
- **The script.** One transaction. It makes the table, writes each user's default order from both `Position` columns, the inbox first, then by position, then by id, which is the order the board had; reads what it wrote back and compares it with that order both ways, stopping with nothing changed on a difference; then drops the two columns. The positions are read through `sp_executesql`, so a second run still compiles and is refused by the guard. Tried with `sqlcmd` on a database made for it: the first run went through, the second said "Schema version 9 is already applied."
- **Build and tests.** No warnings; 403 tests pass, 326 before. Without a database, `ArrangedColumnsTests`, `CardMovesTests`, `CardPlacesTests` and `BoardTests`: text that cannot be read, an id twice, a card that is gone, a new card to the shortest column, the leftmost of equals, the view's own arrangement before that of all the cards before the default order, the higher id of two changed at the same time. `CardArrangementServiceTests`: nothing stored until a move and then the whole arrangement; widths and views apart; the end of a column, an empty column and the four steps; a move that changes nothing stores nothing; a deleted project, a project put in and taken out of a view, a deleted view and somebody else's; a member's arrangement is the member's own; two users. `UpgradeTests` took the script in by its number, and its own test gives a user the inbox out of first place, three cards at one position, one of them shared, and compares the order written with the board's before. A script that cannot drop a column leaves the order and no table. `SchemaMappingTests`: the table, its two unique keys with "All" counted as a value, the default order of a view refused. `ReadOnlyUserTests`, `SharingTests`, `AccountServiceTests` and `DemoServiceTests` grew with the arrangements.
- **Two changes at the same moment,** made to happen with `BeforeCommand`. The first move in two windows before a row exists: one row, with both moves. A move while another window moves a card of the same arrangement: both moves. A move while another window resets it: the move is applied to the cards as they are dealt after the reset.
- **NDepend.** The accepted ND1407 on `Mortar.Domain` alone. `CardArrangement.MaxColumnCount` is suppressed for ND1804, as the other constants of the domain are.
- **In the browser,** on a database made for it and dropped afterwards, as the local user with six projects and a view of four. At 1400 pixels, three columns: a card moved left from its menu, the menu's four entries with the right ones disabled; a card dragged to the box at the end of another column, onto another card and into an empty column; the inbox dragged out of first place; the box lit under the pointer and gone after the drop; an empty column kept as a gap. At 1600 and at 1100 pixels the four and the two columns were dealt from what was arranged at three, read across; a move at two left the three as they were. The reset, which then dealt the three from the two; its entry disabled wherever nothing is arranged. The view dealt from the arrangement of all the cards, moved, and "All" unchanged by it. Wide, Narrow and Standard at one width, each with its own columns. A half-typed add box kept through a move of another card and of its own. Two tabs at three columns: a move in the one that was out of date kept the other's move; a reset from the one that was out of date; a move in a tab that still showed the arrangement the other had reset. At a phone's width: one column, the menu with up and down alone, and "Reset this arrangement" in the Layout menu. The demo: its cards in the order of its content, and a move refused with the demo's message, the cards staying. The boxes in the dark mode. The app's log had no error of this step.
- **Not run.** A drag with a real pointer: the drags were made by the browser tool, twice with the browser's events sent by script, so the card that follows the pointer was not seen. Of the tool's eight drags two ended with no drop: each time the tool let go in the instant it came over the card, before the browser had sent the `dragover` that allows a drop, which a hand cannot do. A slow connection, where a view with an arrangement shows the spinner until the width is known. A member of a shared project in a browser, which the tests carry. The script against a copy of the real data. Firefox and a touch screen.
- **Departures from the plan's wording, and choices made while building.**
    - R5 says that cards an arrangement does not hold go in the order the projects were made. Built as the order they **came to the user**: an own project by when it was made, a shared one by when the user joined it, the inbox first, the id last. A project somebody shared years after making it then comes last, as a new one does, and not among the old ones.
    - The default order is one column in the same JSON, `[[1,3,2,4]]`. A user who signs in after the script has no such row, and R5 alone gives the order.
    - `CardArrangements.Version` is a row version that EF Core checks on every write, unlike `Items.Version`: every write of an arrangement depends on what it read. A write that finds the row changed, made first by another window or gone reads again and applies the move again, three times at most, and then gives up without a word.
    - One unique key, on the user, the view and the number of columns, does both jobs of R6: SQL Server counts a null as a value in it, so "All" has one row for a number of columns and a user one default order. A check keeps the default order to "All", and the number of columns between 1 and 12.
    - A new kind of change, `DataChange.CardsArranged`, which the cards page alone acts on.
    - Until the window's width is known, a view where nothing is arranged shows its cards with the grid's classes, as before step 4, so nothing jumps for a user who arranged nothing; a view with an arrangement shows the spinner for that moment.
    - "Reset this arrangement" is not asked about first: it deletes no item, and the cards can be moved again. It never deletes the default order.
    - A stored id whose project is gone stays in the row until that arrangement is next written, and is passed over each time it is read.
    - The demo arranges nothing: its cards are dealt in the order `DemoContent` adds its projects, and `DemoContent.Version` did not change, the content being the same.
    - The page, not `CardGrid`, holds `BreakpointWatcher`, since the number of columns is part of what a move names.
- **The maintainer's review,** the same day: all of it tested, working, and committed. Nothing was said against the choices above. Two changes to the item's dialog came out of the testing and are not part of this plan: [../now.md](../now.md) has them.