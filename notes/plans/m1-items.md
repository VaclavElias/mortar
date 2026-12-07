# M1, items for one user

The first milestone that stores anything: one signed-in user, their inbox, projects, labels and items, in the list view and on a first cards page. Planned 2026-12-04, built in seven steps and accepted by the maintainer on 2026-12-06. What it built is described in [the instruction file](../../.github/copilot-instructions.md) and each step has its dated line in [../now.md](../now.md); this page keeps what stayed open and the answers the work stands on. The decisions are D1 to D26 in [foundation.md](foundation.md).

## What M1 gives

You can sign in with Google, capture an item in the inbox, open it to write its notes in Markdown, mark it done, star it, archive it, several at once, sort it into one or more projects, label it, and find it again by project, label, star or archive. Projects show as cards, grouped into views, with an item dragged between them. Everything is yours alone: the card wall and saved views are M3, sync M4 and sharing M6, as the roadmap was reordered on 2026-12-07.

## Open

Not built, each small. Three are steps of M2 since 2026-12-07 (the project's colour in the sidebar, the order of projects on the cards page, and with it the order of views if it is wanted):

- The sidebar does not show a project's colour: Bootstrap has no utility that colours text by the current theme, so it needs a small class.
- The order of projects on the cards page: a position per project, and in `ViewProjects` when a view has an order of its own. An order, not a column, since the cards are dealt into columns by the window's width.
- The sidebar has no add button or row menu for labels, since a label is made in its project. Accepted for now; the maintainer is using the app to see whether it is missed.
- A dragged card item fades towards its edges when it is long. Windows does it, and the maintainer accepts it (2026-12-06); the way round would be a small script (`setDragImage`).
- Views list in the order they were created; there is no `SortOrder` column until reordering is wanted.

Not checked in a browser by the assistant:

- Dragging a card by its title in Firefox. The title is a `span` with a button's role so that Firefox can start a drag from it, and that was only run in Chromium.
- A very long note in the dialog: how the box scrolls and how typing feels when every keystroke goes to the server.
- The bar of the selection on the Archive page, where its button reads "Move out of the archive".
- What follows the pointer in any drag: the browser tools do not show it. The maintainer confirmed that a dragged label chip has no corners (2026-12-06).

## Refactors

Seven were proposed on 2026-12-06 from NDepend's remaining issues and a read of the components, and the maintainer agreed to all. R1 to R6 are built in step 7.2: `ViewTabs`, `LabelBadge`, `ConfirmDelete`, `ProjectHeader`, `ItemListBar` and `LabelGroups`. R7 was to leave `ItemService` whole, since most of its 24 methods are one-line overloads over three private ones and splitting it would spread the inbox rule; NDepend's remark is suppressed with that reason. NDepend reports no issues after them. An eighth followed the same day, at the maintainer's suggestion: `CancellableComponent`, the base class of the eleven components that cancel their work when they leave the page (step 7.3, waiting on review).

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