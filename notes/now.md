# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-07: M1 is done and committed, with the changes from your review of step 7. Step 7.2, the refactors, is committed too. Step 7.3, the base component for cancellation, is committed too. The welcome page at `/` is committed (step 1 of the welcome page and the demo). The read-only guard (step 2) is committed too. The demo's content (step 3) and the way in to it (step 4) are committed too. Step 5, the README and the reduced plan, is committed too, which ends that piece of work. The cards page's layouts and its remembered view are committed too. The counts of open items in the sidebar are committed too, and Mortar is deployed to an Azure web app by a manual workflow. The version rule, the list's copy button and the changes for a narrow screen are committed too. The cards dealt into columns are committed too. The label dragged from the sidebar onto an item is committed too. The roadmap was reordered: M2 is everyday use, and its first step, search, waits on your review. You can sign in, add items, open one to write its notes, mark them done, star and archive them, several at once, sort them into projects, label them and drag them between project cards; a visitor can look round a read-only demo. Since 2026-12-09 Microsoft sign-in is committed, and sharing was brought forward: its step 1 waits on your review.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- ⏸ To decide: [plans/m3-rework-feedback.md](plans/m3-rework-feedback.md) and [plans/m3-rework-feedback-v2.md](plans/m3-rework-feedback-v2.md) are both taken into the plan and can be deleted. I made neither, so I left them.
- ⏸ To decide, small: `ItemListBar` and the members page each copy to the clipboard with code of their own, and could use the new `CopyButton`. Not done, being outside the step.
- ⏸ Review the [seasonal sky and footer](plans/seasons.md#sky-and-footer-in-0240) in 0.2.4.0. Try a summer day for the dragonfly and a night in any season for the comet and meteors. This work is separate from M3.
- ⏸ Review step 2 of M3, the tests of an upgrade (0.2.5.0, the seasonal sky having taken 0.2.4.0). Tests alone: no script, and nothing of the application changed, so there is nothing to try in the browser. To read: `tests/Mortar.Tests/Database/version-7-data.sql`, the rows every later script will be run against, and `UpgradeTests`. What was run → [plans/m3-rework.md](plans/m3-rework.md#review-so-far).
- ⏸ To decide, small: the same label put on an item twice at the same moment, or the item added to the same project twice, ends the second with an error (F17 in the plan, made to happen in a test, not seen in a browser). Planned for step 6, which rewrites that code; say if you want it caught sooner, as the star's is.

## 1. Roadmap

The milestone in hand first, then the next ones in the order I think they should go. The detail of each is in [plans/foundation.md](plans/foundation.md).

- ✅ **M0, the ground** - a clean, empty app on the agreed conventions (done 2026-12-04):
    - ✅ Conventions, AI instructions, commit rules and the notes folder.
    - ✅ Bootstrap 6 Alpha 2 (yours).
    - ✅ Template clean-up and the Mortar shell, accepted; the light and dark switch.
- ✅ **M1, items for one user** - the core, usable alone (done 2026-12-06); what stayed open → [plans/m1-items.md](plans/m1-items.md):
    - ✅ The M1 plan, with Q10 to Q15 settled (2026-12-05).
    - ✅ Step 1, the solution split and the test project (2026-12-05).
    - ✅ Step 2, the schema as a hand-written SQL script, the entities and the `DbContext` on LocalDB (2026-12-05).
    - ✅ Step 3, Google sign-in on cookie authentication, the inbox at first sign-in, Data Protection keys persisted (2026-12-05).
    - ✅ Step 4, items in the inbox: quick add, the list, done, star, archive, the Starred and Archive pages (2026-12-05).
    - ✅ Step 4.1, Mortar's colours: eight London autumn colours over Bootstrap's roles, two of them extra themes (2026-12-05).
    - ✅ Step 4.2, seasons: the autumn scene behind the sign-in page, a footer strip in the shell, a favicon (2026-12-05).
    - ✅ Step 5, projects: create, rename, delete; an item in several projects; a first cards page with drag between projects (2026-12-05).
    - ✅ Step 5.1, the changes from your review of step 5 (2026-12-05).
    - ✅ Step 5.2, views of the cards page, a colour per project and the user's main colour (2026-12-05).
    - ✅ Step 5.3 and 5.4, the changes from your reviews of step 5.2 (2026-12-05).
    - ✅ Step 6, labels per project, with the label filter, and the review changes 6.1 and 6.2 (2026-12-06).
    - ✅ Step 6.3, leaves carried across the sign-in page (2026-12-06).
    - ✅ Step 7, the item dialog and bulk actions (2026-12-06).
    - ✅ Step 7.1, the changes from your review of step 7 and NDepend (2026-12-06).
    - ✅ Step 7.2, the refactors R1 to R6 and slower ground leaves (2026-12-06).
    - ✅ Step 7.3, a base component for cancellation (2026-12-06).
- ✅ **M2, everyday use** - what daily use of Mortar asks for, each a step of its own (done 2026-12-25):
    - ✅ Search: the box in the top bar, over titles and notes (2026-12-07). Full-text search can replace the query later.
    - ✅ "New item" in the sidebar: capture from any page, with the project chosen (2026-12-07).
    - ✅ The order of projects on the cards page: a position per project, the inbox always first, by drag and by a menu (2026-12-07; `sql\004-project-positions.sql`).
    - ✅ A hint that an item has notes: the first line in a list, an icon on a card (2026-12-09).
    - ✅ The sidebar's counts follow a change to an item, through `ChangeNotifier` (2026-12-09).
    - ✅ Keyboard shortcuts in the list (2026-12-25).
    - ✅ A project's colour in the sidebar (2026-12-25).
    - ✅ Added after it, by your request: filters in the search (2026-12-25).
    - ✅ Added after it, by your request: a title and its notes typed in one line (2026-12-25).
- 🟡 **M3, cards you arrange and refactoring round 3** - proposed 2026-12-25, merged with its feedback the same day and with a second review after it → [plans/m3-rework.md](plans/m3-rework.md); the six directions are agreed, the go-ahead was given and the masonry card wall stays dropped:
    - ✅ Step 1, edits protected: notes are not overwritten, a conflict is shown, "Saved" is true (2026-12-25; `sql\008-item-version.sql`).
    - ⏸ Step 2, tests that upgrade a database and run two changes at once (2026-12-25; waits on your review).
    - ⬜ Step 3, the board holds each item once, so a tick shows on every card.
    - ⬜ Step 4, every card stays in the column and the place you give it, for each number of columns.
    - ⬜ Step 5, read models for the lists and the dialog, and the caller set at the edge.
    - ⬜ Step 6, an item's place in a project and its labels there, kept by the database.
    - ⬜ Step 7, when an item was done and archived, and deleting one.
    - ⬜ Step 8, saved searches.
    - ⬜ Step 9, a page takes a change in place.
    - ⬜ Step 10, the instruction file cut down; can move earlier.
    - 💡 Later, with a plan of its own: telling a page of a change made in another tab or by somebody else.
- ⬜ **M4, GitHub Issues** - needs nothing of sharing: a project is linked by its owner:
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- ✅ **M6, sharing** - brought forward by the maintainer (2026-12-09), the design agreed the same day, done 2026-12-09; what stayed open → [plans/m6-sharing.md](plans/m6-sharing.md):
    - ✅ Step 1, project members with a role (Owner, Editor, Viewer) and access checked per membership (2026-12-09; `sql\005-sharing.sql`).
    - ✅ Step 2, an invitation by a link the owner copies, the members of a project, leaving one (2026-12-09; `sql\006-invitations.sql`).
    - ✅ Step 3, personal stars and who added an item (2026-12-09; `sql\007-item-stars.sql`).
- ✅ **The welcome page and the demo** - no milestone number (done 2026-12-07); what stayed open → [plans/welcome-and-demo.md](plans/welcome-and-demo.md):
    - ✅ Step 1, the welcome page at `/` and the inbox at `/inbox` (2026-12-06).
    - ✅ Step 2, read only: the guard in every changing service method (2026-12-06).
    - ✅ Step 3, the demo's content and its rebuild (2026-12-07).
    - ✅ Step 4, the way in and the shell (2026-12-07).
    - ✅ Step 5, the notes and the README (2026-12-07).
- 🟡 **Hosting** - no milestone number; yours. Mortar runs on an Azure web app with Azure SQL, deployed by a manual workflow (2026-12-07). Open: a domain of its own, the browser's warning about the Azure address, the demo switched on there (`Demo:Enabled`).
- 💡 **Unscheduled** - ideas with no milestone yet:
    - Snooze and due dates with a reminder.
    - A third sign-in provider (GitHub), and linking a second login to a signed-in user, so one person with Google and Microsoft is one user.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search in place of M2's simple one.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).

## 2. Done

Newest first, one dated line each. The line of what waits on review says what was validated; once a step is committed its line shrinks to what it was, since the commit holds the rest.

- 2026-12-25 - M3 step 2, the tests of an upgrade (0.2.5.0; no script; waits on review). Tests alone. `DatabaseFixture.AtVersionAsync` builds a database at an older version and `UpgradeAsync` runs the later scripts; `version-7-data.sql` is what a database at version 7 held, two users who share projects; `DatabaseSnapshot` compares every row before and after; `UpgradeTests` says that no later script loses anything, that the owner and the member find through the services what they had, that script 008 does what it says, that a script which fails changes nothing and that one run twice is refused. A new script is taken in by its number. Two changes at the same moment were tried on the other changes of an item and found F17. Validated: no warnings, 316 tests with 8 new; NDepend with ND1407 alone; the tests seen to fail against a made-up script that lost a star, a label's name, a column and a table. Not run: a browser, there being nothing to see.
- 2026-12-25 - M3 step 1, edits protected (0.2.3.0; `sql\008-item-version.sql`). `ItemService.SaveTextAsync` takes the place of `UpdateAsync`: it stores only the text that was edited, overwrites nothing that changed since the edit began, and says how it ended. `Items.Version` is a row version that this save alone checks. The dialog keeps an `ItemDraft` and shows a conflict with `TextConflict`; a draft that could not be stored is offered by `DraftBar` above every page.
- 2026-12-25 - [Second review of the merged M3 plan](plans/m3-rework-feedback-v2.md). An isolated EF Core 11.0.1 model generated the composite keys and tracked a placement removal without changing the item. No database was connected. Mortar's mappings, concurrent writes and SQL upgrades remain to be tested.
- 2026-12-25 - M3 feedback drafted separately from the current plan. The links, file formatting and unchanged original plan were checked. No application or database changes.
- 2026-12-25 - Notes typed and left with Back are stored (0.2.2.2). `ItemDialog` stores its title and notes when it is taken away with its page, not only when it closes.
- 2026-12-25 - A change outlives its page (0.2.2.1). A component passes its `DisposalToken` only to what loads; the 59 calls that change something, and the import, take none, so leaving a page stops its loading and nothing else. What follows a change looks first whether the page is still there: a new view, leaving a project and accepting an invitation do not pull the user back, and a dialog that is gone is not closed again. `CancellableComponent` drops only a cancelled query (`DatabaseErrors.IsCancelledQuery`) and no other error of the database, so a change that failed does not pass unnoticed.
- 2026-12-25 - A title and its notes in one line, and an ended circuit (0.2.2.0). In every add box `Plot improvements: - Add a dropdown - Check the names` makes an item with a list in its notes, and `[]` or `[x]` in place of the dashes a checklist (`CapturedText`); a line under the box says what will be added (`CaptureHint`). The circuit ended when a page was left while its query ran: SqlClient can report the cancelled query as a `SqlException`, and Blazor ignores only a cancelled task. `CancellableComponent` now drops such an error of a component that is gone, for its loading and for its events.
- 2026-12-25 - Filters in the search (0.2.1.0). `SearchQuery` writes and reads `label:to-do`, `project:the-cabin`, `in:inbox`, `in:archive` and `is:starred`; `SearchBox` came out of `MainLayout` and holds the filter of a label's, a project's, the starred and the archive page, so that typing on narrows it; "/" goes to the box, and a search that was sent gives the keys back to the list. A filter finds what its page shows, so not the archived items unless `in:archive` stands beside it; words alone search the archive as before.
- 2026-12-25 - M2, its last two steps (0.2.0.0), which ended M2: the keys of a list (`wwwroot/shortcuts.js`, `data-key`, `ShortcutsDialog`) and a project's folder in the sidebar filled in its colour (`nav-coloured-icon`).
- 2026-12-23 - Save in the item's dialog (0.1.19.3): "Save" above the notes, or Ctrl+Enter in them, stores them, shows them as they read and leaves the dialog open; the line beside it says "Not saved yet" and "Saved".
- 2026-12-18 - [Welcome and About wording](plans/welcome-and-demo.md) (0.1.19.2): the introduction describes a to-do list and shows how a single task can belong to two projects. The signed-in app still calls tasks items.
- 2026-12-18 - [Sunlit M](plans/seasons.md) (0.1.19.1): the welcome page, header and favicon share one mark.
- 2026-12-18 - [Seasons](plans/seasons.md) (0.1.19.0), committed. One park in four seasons, a night sky, a quieter signed-in view and personal choices of season and motion.
- 2026-12-18: the highlight under the pointer and semicolons in the import (0.1.18.1): `ItemRow.razor.css`, the hover rule in `ProjectCard.razor.css`, no underline on `opens-item`; `Csv.Read` picks commas, semicolons or tabs from the first line. Decided the same day: the import stays as it is, always adding, labels by name in the default colour, the apostrophe before a cell a spreadsheet would run.
- 2026-12-18: the condensed rows, which the sidebar and the labels follow, and the export and import of items (0.1.18.0): `Density` in `UserSettings`, "Rows" in `UserMenu`, `data-density` and its rules in `app.css`; `ItemTransferService`, `Csv`, `ImportResult`, `Export/ExportEndpoints` and "Your items" on the account page. All four densities stay, by your decision.
- 2026-12-18: the about page, the account page with its danger zone and the tests' set-up, which ended the third refactoring round (0.1.17.0): `Pages/About.razor`, `Pages/Account.razor`, `AccountService` and `UserData`; "Card views" in the sidebar; `DatabaseFixture.SignInNewUserAsync` and `AddMemberAsync`.
- 2026-12-18: the third refactoring round, part 4, the CSS (0.1.16.1): `ReconnectModal` and `#blazor-error-ui` in Bootstrap's look, the cursor rules in `app.css`. Validated: a build with no warnings, 205 tests, NDepend showing ND1407 alone; on localhost the cursors of a title, a chip, a card's item and its title, the inbox card's header and a sidebar label read from the page, the error strip shown by hand, and the reconnect dialog by stopping the server: one line and the spinner while it tried again. Not checked: the dialog's failed and paused states, the strip after a real failure and its dismiss button, a project card's header, dark mode, a narrow screen.
- 2026-12-18: the archive's count (`OpenCounts.Archived`), the tick in a `MenuChoice`, and the third refactoring round, part 3, the leftovers (0.1.16.0). Validated: a build with no warnings, 205 tests, NDepend showing ND1407 alone; on localhost the error page at `/Error`, a project added from the sidebar's box and an item from a card's box, both focused, the tick in a row's labels menu, its projects menu and the cards' labels menu, and the archive showing 1 after an item was archived. Not checked: the error page after a real failure outside Development, dark mode, a narrow screen, the ticks in the members page's role menu and the two view menus.
- 2026-12-18: the third refactoring round, part 2, the services (0.1.15.4): `Access.OwnedBy` in `ProjectService`, `SharingService` and `NextPositionAsync`; `ProjectService.ChangeOwnAsync`; `ItemService.FindEditableAsync` and `SearchPattern` with `SearchPatternTests`, seen through `InternalsVisibleTo`; `SignInError`; `Label.DefaultColour`; `InboxProject`. NDepend's ND1803 on `SearchPattern` is accepted in `GlobalSuppression.cs`: nested and private it could not be tested. Validated: a build with no warnings, 205 tests (the 7 new ones are the search patterns'), NDepend showing ND1407 alone; on localhost the three sign-in errors on the welcome page and none without one, an unconfigured provider sent there, a first sign-in with its inbox and labels, a project made, coloured and renamed, a label added in the label bar in Slate, and a search with a wildcard in it. Not checked in the browser: deleting a project, an invitation and taking a member out, a label dragged from the sidebar; the tests cover the services behind them.
- 2026-12-18: the third refactoring round, part 1, the components (0.1.15.3): `ModalDialog` with `ModalDialog.razor.js` (the script that was `ItemDialog.razor.js`), `ChoiceChip`, `MenuChoice`, `NotFoundState`, `NavCount`, `NavSectionHeading`; the stale mentions of `ItemService.Captured` corrected. Validated: a build with no warnings, 198 tests, NDepend showing ND1407 alone; on localhost a project added from the sidebar, an item added in the new-item dialog with its place chosen, the item's dialog opened, a label ticked, notes typed and stored on Escape, a label and a card layout chosen from menus, the open count in the sidebar, and the three not-found pages. Not checked: a narrow screen, a touch screen, the demo's read-only user, the members page's role menu.
- 2026-12-18: the theme preview (0.1.15.2): `Pages/Theme.razor` at `/theme` inside the shell, no longer anonymous or static, in a user's words with a developer's names in brackets, the colours first, the main colour second, the roles last; "Theme preview" in the user's menu, under the main colour. Validated: a build with no warnings, 198 tests and NDepend showing ND1407 alone before the page's wording changed, a build after it; on localhost `/theme` signed out goes to the sign-in page, and signed in the link in the menu opens the page inside the shell, looked at in light and in dark. Not checked: a narrow screen, the demo's read-only user.
- 2026-12-18: the trimmed stylesheet and the copied script (0.1.15.1): Bootstrap's parts used one by one in `custom.scss`, without accordion, breadcrumb, carousel, nav-overflow, navbar, pagination, placeholder, popover, progress, stepper and toasts; `build.mjs` copies and checks `bootstrap.bundle.min.js` and its map. Validated: `npm run css` and `css:check`, the copy and the check proven by taking the script away; by script, none of the 85 classes and 152 custom properties that left the stylesheet is used in the app's sources; a build with no warnings, 198 tests; on localhost the inbox in dark, an item added, a row's labels menu and the item's dialog. Not checked: NDepend (no C# changed), light mode, the cards, the drawer on a narrow screen, a tooltip, the workflow on GitHub.
- 2026-12-18: thirteen colours and the roles (0.1.15.0): `Colour` with `Pond`, `River`, `Dusk`, `Heather` and `Rose`, in the wheel's order; every colour a theme of its own name, `ColourExtensions.Key` and `ThemeClass` without a table; `$roles` in `custom.scss`, primary now `sky`, accent `heather`, info `river`; `UserSettings.DefaultPrimaryColour`; `card-subtle` for a project's header; `app.css` on the roles' colours; `build.mjs` checks the enum against the stylesheet and compares without line endings; `styles.yml`; `libman.json` and the unused files under `wwwroot/lib/bootstrap` deleted. Validated: `npm ci`, `npm run css` and `css:check`; a build with no warnings, 198 tests, NDepend showing ND1407 alone; on localhost `/theme` in light, and signed in, with a project, a label and an item seeded in each colour: the cards in light and in dark, the picker of the main colour with its thirteen swatches, purple picked as the main colour, a label's page. Not checked: a narrow screen, `/theme` in dark with the new colours, the colour picker of a project and of a label, the welcome page, a form's validation colours and the error boundary, the workflow on GitHub, a publish, the deployment.
- 2026-12-18: Bootstrap compiled from its Sass, and the theme page (0.1.14.0): `Styles/custom.scss` and `npm run css` in place of Bootstrap's stylesheet and `palette.css`; `/theme`.
- 2026-12-09: the refactoring (0.1.13.0): `EmptyState`, `ProjectCard`, `ItemRow`, `ChangeNotifier` with `DataChange`, `RequiredText` for the one rule of a name and a title, `ItemService.SetInProjectAsync`; the sidebar's counts follow a change to an item.
- 2026-12-09: the add button of a card (0.1.12.1): `theme-primary` taken off it, so it follows the header's colour.
- 2026-12-09: a hint that an item has notes (0.1.12.0): `MarkdownRenderer.ToFirstLine` and `NotesHint`, the first line of the notes after the title in a list, an icon on a card and on a narrow screen.
- 2026-12-09: a spinner on a project's members and on an invitation (0.1.11.3): `Loading` in `Members.razor` and in `Invitation.razor`.
- 2026-12-09: the cards while a view loads (0.1.11.2): `Cards.IsViewMissing` counts only what was loaded for the address shown, so the way from all the cards to a view does not say the view is gone; `Loading` until the first cards are there.
- 2026-12-09: a spinner while items load (0.1.11.1): the `Loading` component, in `ItemList` until its items are there and on a project's page until the project is.
- 2026-12-09: M6, sharing, step 3 (0.1.11.0; `sql\007-item-stars.sql`, which drops `Items.IsStarred`): `ItemStars`, a row for each user's star, a viewer's too; the item's dialog says who added it where that can be somebody else. The maintainer took M6 as done.
- 2026-12-09: M6, sharing, step 2 (0.1.10.0; `sql\006-invitations.sql`): `ProjectInvitations` and `SharingService`; the members page of a project, with links for an editor or a viewer, the members' roles, taking a member out and leaving; the page that accepts a link; a viewer's controls disabled.
- 2026-12-09: M6, sharing, step 1 (0.1.9.0; `sql\005-sharing.sql`): `ProjectMembers` with a role and a member's own card position, `Items.CreatedById`, `Project.Role` for the signed-in user, and `Access`, the one place that says who sees and who changes what, behind every query of the services.
- 2026-12-09: sign-in with a personal Microsoft account (0.1.8.0): `AddMicrosoftAccount` on the `consumers` endpoints, `/auth/sign-in?provider=...`, a button on the welcome page for each provider that is configured. The maintainer registered Mortar and signed in for real.
- 2026-12-07: M2, the order of projects on the cards page (0.1.7.0): `Project.Position`, `ProjectService.MoveAsync`; a card is dragged by its header or moved from its menu; `CardDrag` took the drag state out of `Cards`.
- 2026-12-07: M2, "New item" in the sidebar (0.1.6.0): `NewItemDialog` captures into the inbox or one project; `ItemService.Captured` tells `ItemList`, `Cards` and `NavMenu`. Known: on a narrow screen the page behind the dialog can scroll, left as it is by your decision.
- 2026-12-07: M2, search (0.1.5.1): the top bar's box goes to `/search?q=...`; `ItemService.GetMatchingAsync` finds the items that hold every word in the title or the body, the archived too. The cross or Esc ends the search and goes back to the page it started from. With it, an icon per choice in the cards' "Labels" menu. Firefox has neither the cross nor the event, by your decision for now.
- 2026-12-07: a blank line above every one-line `if` that returns (0.1.4.1), with the rule in the instruction file.
- 2026-12-07: a label dragged from the sidebar onto an item (0.1.4.0): `LabelDrag` carries the name from `NavMenu` to `Cards` and `ItemList`; `ItemService.AddLabelByNameAsync` puts on the label of that name in the item's project and makes it where the project has none.
- 2026-12-07: the cards page (0.1.3.0): the cards dealt into columns (`CardGrid`, `CardColumns`, `BreakpointWatcher`), the "Layout" button hidden below `md`. NDepend's ND1407 on `Mortar.Domain` is reported from here on and left, by your decision. You kept the four layouts for now, to try them longer.
- 2026-12-07: a narrow screen (0.1.2.0): the item dialog's header in two lines, the light and dark switch in the user's menu, the sidebar's drawer closing after a link (`wwwroot/sidebar.js`).
- 2026-12-07: the list of items (0.1.1.0): "Copy" puts the selected rows on the clipboard as a Markdown task list (`ItemMarkdown.ToList`); padding beside the selection boxes.
- 2026-12-07: the version has four numbers, and the instruction file says which one an assistant raises with its work.
- 2026-12-07: the deploy workflow, `.github/workflows/mortar-app.yml`: run by hand, it builds on .NET 11 and deploys to the Azure web app `mortar-app`, signing in as a managed identity through a federated credential. The maintainer set up Azure and ran it; the deployed app works.
- 2026-12-07: counts in the sidebar: the inbox, Starred, every project and every label name show their open items (`ItemService.GetOpenCountsAsync`, `OpenCounts`), counted when the sidebar loads and not refreshed when an item changes.
- 2026-12-07: the cards page: a "Layout" menu (`CardLayout`: Standard, Wide, Narrow, Gradual) in `CardOptions`, the view the page shows remembered (`UserSettings.CardsViewId`), and the ground leaves 25% slower.
- 2026-12-07: the welcome page and the demo, step 5: the README says what works today and what is planned; the plan reduced to what stayed open.
- 2026-12-07: the welcome page and the demo, step 4: `GET /auth/demo` and the button "Demo (read only)" while `Demo:Enabled` is true; `MainLayout` cascades `IsReadOnly`; `DemoBar`, the line above every page; the controls that create disabled; `DemoRefusal`, the message when a change is refused, in the shell and in the item's dialog.
- 2026-12-07: the welcome page and the demo, step 3: `DemoContent`, the demo as code (seven projects, three views, 86 items); `DemoService`, which builds it as one user and replaces it on a new version or after `Demo:RebuildAfterDays`; `DemoBuilder`, which runs it beside the start while `Demo:Enabled` is true; `UserService` logs a sign-in.
- 2026-12-06: the welcome page and the demo, step 2: the read-only claim, `CurrentUser.GetIdForWritingAsync` and `GetIdForCreatingAsync` in the 27 changing service methods, and `ReadOnlyUserTests`.
- 2026-12-06: the welcome page and the demo, step 1: `Welcome.razor` at `/` and `/sign-in` with the words above the card, centred by what is seen; the inbox at `/inbox`; `LocalUrlOrInbox`; the head's description and Open Graph tags.
- 2026-12-06: M1 step 7.3: `CancellableComponent`, the base class of the eleven components that cancel their work when they leave the page.
- 2026-12-06: M1 step 7.2: the refactors R1 to R6 (`ViewTabs`, `ProjectHeader`, `ItemListBar`, `ConfirmDelete`, `LabelBadge`, `LabelGroups`), `ItemService` left whole (R7), and the ground leaves twice as slow.
- 2026-12-06: M1 step 7.1: NDepend set up (`Mortar.ndproj` tracked, `GlobalSuppression.cs`, ND2001 off) and its issues brought from 25 to 7; private static fields renamed to `_camelCase`; the item dialog gives up the focus when it closes; the ground leaves roam half the page's width; the M1 plan reduced.
- 2026-12-06: M1 step 7: the item dialog with Markdown notes (`MarkdownRenderer`, Markdig), and the bar that acts on several selected rows. M1 accepted.
- 2026-12-06: M1 steps 6.2 and 6.3: coloured label icons in the sidebar; leaves carried across the sign-in page, their number in configuration.
- 2026-12-05: M1 steps 6 and 6.1: labels per project with a colour (`sql/003-label-colours.sql`), the filter and the box that edits them, a page per label name, a label dragged onto a row, three ways to show labels on a card.
- 2026-12-05: M1 steps 5 to 5.4: projects, the cards page with drag between cards, views, a colour per project, the user's main colour (`sql/002-views-colours-settings.sql`), one header row for every page, the sidebar's row menus.
- 2026-12-05: M1 steps 4 to 4.2: items in the inbox with done, star and archive; Mortar's palette over Bootstrap 6; the autumn season.
- 2026-12-05: M1 steps 1 to 3: the solution split and the tests, the schema (`sql/001-initial.sql`) with the entities and `MortarDbContext`, Google sign-in on cookie authentication with the secret in Azure Key Vault.
- 2026-12-04: M0: the template cleaned up, the Mortar shell on Bootstrap 6, the light and dark switch; Q1 to Q15 answered over these days and recorded as decisions in [plans/foundation.md](plans/foundation.md).
- 2026-12-02: Name chosen (Mortar), repository created on .NET 11, conventions and notes set up.