# M3, cards you arrange and refactoring round 3

Proposed 2026-12-25, waiting on the maintainer; nothing here is built. The masonry card wall is dropped by the maintainer's decision of that day: cards that stay where they are put do what it was wanted for. The roadmap is [../now.md](../now.md).

## Goal

1. Every card stays where you put it: in which column, and where in the column. Each layout has its own arrangement.
2. What the prototype taught is built in properly, the database included, before GitHub sync (M4) stands on it.

This is a rework in steps and not a rewrite. The layers, the services over `IDbContextFactory`, `Access` as the one place for who sees what, the hand-written scripts and the tests stay: they carried sharing, the demo and the import without a change of direction. The data stays too: each script converts what is there.

## What the review found

| | Finding | Where | Why it matters |
|---|---|---|---|
| F1 | The cards have one order, dealt left to right in code, so no card can be put in a column | `CardColumns.Deal`, `Projects.Position`, `ProjectMembers.Position` | The maintainer's request |
| F2 | Who owns a project and who is a member are kept in two ways, so nearly every access rule asks two questions | 16 conditions, most of them in `Access` | Each new query must remember both |
| F3 | Saving an item writes its title and its notes together | `ItemService.UpdateAsync` | In a shared project, somebody who changes the title with an old dialog open puts the old notes back over newer ones |
| F4 | A change is heard only in the browser tab that made it | `ChangeNotifier`, one per circuit | Members do not see each other's changes, and an issue that arrives from GitHub would not show |
| F5 | A service can work only for somebody who is signed in to a page | `CurrentUser` | A sync that runs in the background has nobody signed in |
| F6 | Every list is a query of its own, and search is one more | five `Get` methods of `ItemService` beside the search | A saved search would be one more |
| F7 | An item knows that it is done or archived, not when | `Items.IsDone`, `Items.IsArchived` | The archive cannot show the last archived first, and GitHub sends the time an issue was closed |
| F8 | An item cannot be deleted, only archived, though Q15 of [m1-items.md](m1-items.md#settled-questions) says it can | no method and no button | A wrong item stays for ever |
| F9 | A row of a list, an item on a card and the dialog each hold their own done tick, and three classes each remember what is dragged | `ItemRow`, `ProjectCard`, `ItemDialog`; `CardDrag`, `LabelDrag`, `ItemList` | A change is made two or three times |
| F10 | The sidebar, the list, the cards and the dialog each load the projects, and most the labels or the views too | `GetProjectsAsync` is called from five components | Opening one item loads every project and label again |

## Proposed decisions

| | Decision | Why |
|---|---|---|
| R1 | An arrangement belongs to a **number of columns** and not to the layout's name | "Standard" is 4 across on a wide screen and 3 on a smaller one, and four columns do not fit in three. Switching from Standard to Narrow on one screen goes from 4 to 6, so each still has its own. Two layouts that both give 6 share one |
| R2 | Each view has its own arrangements, and "All" has its own | A view shows a few of the projects; places taken from "All" would leave empty columns |
| R3 | The inbox is a card like the others and can be moved. It starts first | One rule for every card |
| R4 | Until something is moved, the cards are dealt as today. The first move stores the whole arrangement as it is shown | Nobody has to arrange anything |
| R5 | A card with no place yet, such as a new project's, goes to the bottom of the column with the fewest cards. A project that is gone is passed over | A new project never moves the others |
| R6 | An arrangement is one row, `CardArrangements` (user, view, number of columns), with the columns as JSON: `[[1,7],[3],[],[9]]` | It is read and written whole and nothing searches in it. Two screens of different widths do not overwrite each other |
| R7 | The owner of a project gets a row in `ProjectMembers` with the role Owner, and at most one is allowed. `Projects.OwnerId` stays, since items follow it. Replaces S2 of [m6-sharing.md](m6-sharing.md) | Every rule asks one question: has the user a row, and with which role |
| R8 | `DoneAt` and `ArchivedAt` replace the two yes-or-no columns | See F7. For what is there already the script takes the time of the last change |
| R9 | An item is deleted for good from the archive and from its dialog, asked about first. Only the owner of the item deletes | An editor can archive, which can be undone |
| R10 | A saved search is a name and the text of the search box, in a section of its own in the sidebar. It replaces "saved views: a filter with a layout" | The search has filters already, so nothing new has to be learnt. A card view stays what it is, a set of projects |
| R11 | News of a change goes through the whole app to everybody who can see it, in memory | Mortar runs as one instance. A second instance would need a message service, which can come behind the same class |

## Steps

Each is left for review by itself. A step with a script needs the script run and the new version started together, since the version before it does not run against the changed database.

| Step | What | Findings | Script |
|---|---|---|---|
| 1 | **Arrange the cards.** Drag a card above or below another one or into an empty column; the card's menu does the same with Move up, down, left and right, for a touch screen and the keyboard. "Reset this arrangement" in the Layout menu. The order there is now is kept: the script writes it as an arrangement for each number of columns. With it `CardItem`, one `DoneTick` and one class for whatever is dragged | F1, F9 | `008`: adds `CardArrangements`, drops both `Position` columns |
| 2 | **One rule for access.** The owner as a member | F2 | `009`: adds the owners' rows |
| 3 | **Items.** When an item was done and archived, the archive sorted by it, deleting, and only the changed field stored | F3, F7, F8 | `010`: adds the two times, drops the two bits |
| 4 | **One filter behind every list**, the pages and the search alike, with reading and changing items in two services; then saved searches | F6 | `011`: adds `SavedSearches` |
| 5 | **Live pages.** Changes heard by everybody who sees them, the projects, labels, views and settings loaded once for a circuit, and services that can work for a named user without a page | F4, F5, F10 | none |
| 6 | **The instructions.** `.github/copilot-instructions.md` has grown to about 10,000 words, which every session reads. Cut to the rules, the reasons moved beside the code they explain | | none |

Step 1 is first because it is what was asked for, and because without `Position` step 2 has less to convert. M4 needs steps 3 and 5.

## Not proposed

- **A new first script** in place of `001` to `007`: the databases that exist need the numbered scripts anyway, and there would be two histories to keep the same.
- **Tables for GitHub now.** They come with M4, when the first import shows what they must hold.
- **An order of one's own for the items in a project.** Not asked for: open first, then newest first, stays. If it is wanted it is one column in `ItemProjects`, at any time.
- **Moving a card by touch.** The browser's own drag does not work there, as today; the menu does.

## To find out while building

- The browser says how wide the window is only after the page has started, so the number of columns is not known at first. Proposed: the cards wait for it on the first page load, and the circuit remembers it afterwards. To be looked at on a slow connection.