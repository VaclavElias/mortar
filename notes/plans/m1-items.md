# M1, items for one user

The first milestone that stores anything: one signed-in user, their inbox, projects, labels and items, in the list view and on a first cards page. Planned 2026-12-04, built in seven steps and accepted by the maintainer on 2026-12-06. What it built is described in [the instruction file](../../.github/copilot-instructions.md) and each step has its dated line in [../now.md](../now.md); this page keeps what stayed open and the answers the work stands on. The decisions are D1 to D26 in [foundation.md](foundation.md).

## What M1 gives

You can sign in with Google, capture an item in the inbox, open it to write its notes in Markdown, mark it done, star it, archive it, several at once, sort it into one or more projects, label it, and find it again by project, label, star or archive. Projects show as cards, grouped into views, with an item dragged between them. Everything is yours alone: sharing is M3, the card wall and saved views M2, sync M4.

## Open

Not built, each small, none blocking M2:

- The sidebar does not show a project's colour: Bootstrap has no utility that colours text by the current theme, so it needs a small class.
- Placing a project in a chosen column of the cards page; it would be a position per project in `ViewProjects`.
- The sidebar has no add button or row menu for labels, since a label is made in its project. Accepted for now; the maintainer is using the app to see whether it is missed.
- A dragged card item fades towards its edges. Believed to be Windows, not confirmed; the way round is a small script (`setDragImage`), not tried.
- Views list in the order they were created; there is no `SortOrder` column until reordering is wanted.

Not checked in a browser by the assistant:

- Dragging a card by its title in Firefox. The title is a `span` with a button's role so that Firefox can start a drag from it, and that was only run in Chromium.
- A very long note in the dialog: how the box scrolls and how typing feels when every keystroke goes to the server.
- The bar of the selection on the Archive page, where its button reads "Move out of the archive".
- What follows the pointer in any drag: the browser tools do not show it.

## Proposed refactors

From NDepend's remaining issues and a read of the components on 2026-12-06. Proposals only: none is applied until the maintainer says which.

| # | What | Why | Effort |
|---|---|---|---|
| R1 | Move the view tabs of `Cards`, with their add, rename and delete, into a `ViewTabs` component | `Cards` has 25 methods and 20 fields, and two of its flags are set from four methods; this clears four of NDepend's seven issues | Medium |
| R2 | A `LabelBadge` component for `badge badge-subtle` with a label's theme | Written five times, in `Cards`, `ItemList` and `LabelBar` | Small |
| R3 | A `ConfirmDelete` component for the small alert that asks before a delete | Written in `NavMenu` (twice), `Cards`, `ProjectItems` and `LabelBar` | Small |
| R4 | The page header of `ProjectItems` with its rename into the same pattern as R1, or `NameBox` given the open and close state | `_isRenaming` is set from four methods | Small |
| R5 | Move the bar of the selection out of `ItemList` into `ItemListBar` | `ItemList` has 21 methods; the bar is a unit of its own with its own four actions | Medium |
| R6 | One helper for the heading "Labels of ..." and the grouping of labels by project | The same expression is in `ItemList` and `ItemDialog` | Small |
| R7 | Leave `ItemService` as it is | 24 methods, but most are one-line overloads over three private workers; splitting it would spread the inbox rule | None |

## Settled questions

Answered by the maintainer on 2026-12-05.

| # | Question | Answer |
|---|---|---|
| Q10 | The keys | `int` identity columns |
| Q11 | The web project's name | `Mortar.Web` (renamed in step 1) |
| Q12 | Signing in without Google | A development-only `/auth/dev-sign-in` endpoint |
| Q13 | Markdown | Markdig, with HTML in the source disabled |
| Q14 | The default labels | `urgent`, `waiting`, `idea`, `someday` |
| Q15 | Deleting | An item is deleted for good; deleting a project moves its items that have no other project back to the inbox |