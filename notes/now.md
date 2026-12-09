# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-07: M1 is done and committed, with the changes from your review of step 7. Step 7.2, the refactors, is committed too. Step 7.3, the base component for cancellation, is committed too. The welcome page at `/` is committed (step 1 of the welcome page and the demo). The read-only guard (step 2) is committed too. The demo's content (step 3) and the way in to it (step 4) are committed too. Step 5, the README and the reduced plan, is committed too, which ends that piece of work. The cards page's layouts and its remembered view are committed too. The counts of open items in the sidebar are committed too, and Mortar is deployed to an Azure web app by a manual workflow. The version rule, the list's copy button and the changes for a narrow screen are committed too. The cards dealt into columns are committed too. The label dragged from the sidebar onto an item is committed too. The roadmap was reordered: M2 is everyday use, and its first step, search, waits on your review. You can sign in, add items, open one to write its notes, mark them done, star and archive them, several at once, sort them into projects, label them and drag them between project cards; a visitor can look round a read-only demo. Since 2026-12-09 Microsoft sign-in is committed, and sharing was brought forward: its step 1 waits on your review.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- **Run `sql\007-item-stars.sql`, then review: sharing, step 3 (0.1.11.0).** A star is each user's own, a viewer stars too, and an item's dialog says who added it where that can be somebody else → [plans/m6-sharing.md](plans/m6-sharing.md). To know: the script drops `Items.IsStarred`, so the application and the script go out together, where Mortar is hosted too; a star that exists becomes its item's owner's. With this step M6 is built: say whether it is done, or what it still needs from the plan's Open list.
- Hosting is yours (D14): Mortar is deployed. The demo is off outside Development; `Demo:Enabled` switches it on where Mortar is hosted.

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
- ⬜ **M2, everyday use** - what daily use of Mortar asks for, each a step of its own (proposed 2026-12-07 in this order, when sharing was put last):
    - ✅ Search: the box in the top bar, over titles and notes (2026-12-07). Full-text search can replace the query later.
    - ✅ "New item" in the sidebar: capture from any page, with the project chosen (2026-12-07).
    - ✅ The order of projects on the cards page: a position per project, the inbox always first, by drag and by a menu (2026-12-07; `sql\004-project-positions.sql`).
    - ⬜ The sidebar's counts follow a change to an item (`ItemService.Changed`). They follow a new item already, through `ItemService.Captured`.
    - ⬜ Keyboard shortcuts in the list.
    - ⬜ A project's colour in the sidebar.
- ⬜ **M3, the card wall and saved views**:
    - ⬜ The masonry card wall over the same query as the list. The cards page with its views covers part of this since M1; ask before building whether the wall is still wanted.
    - ⬜ Saved views: a filter with a layout, list or cards.
- ⬜ **M4, GitHub Issues** - needs nothing of sharing: a project is linked by its owner:
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- 🟡 **M6, sharing** - brought forward by the maintainer (2026-12-09), the design agreed the same day → [plans/m6-sharing.md](plans/m6-sharing.md):
    - ✅ Step 1, project members with a role (Owner, Editor, Viewer) and access checked per membership (2026-12-09; `sql\005-sharing.sql`).
    - ✅ Step 2, an invitation by a link the owner copies, the members of a project, leaving one (2026-12-09; `sql\006-invitations.sql`).
    - 🟡 Step 3, personal stars and who added an item (2026-12-09, waits on review; `sql\007-item-stars.sql`).
- ✅ **The welcome page and the demo** - no milestone number (done 2026-12-07); what stayed open → [plans/welcome-and-demo.md](plans/welcome-and-demo.md):
    - ✅ Step 1, the welcome page at `/` and the inbox at `/inbox` (2026-12-06).
    - ✅ Step 2, read only: the guard in every changing service method (2026-12-06).
    - ✅ Step 3, the demo's content and its rebuild (2026-12-07).
    - ✅ Step 4, the way in and the shell (2026-12-07).
    - ✅ Step 5, the notes and the README (2026-12-07).
- 🟡 **Hosting** - no milestone number; yours. Mortar runs on an Azure web app with Azure SQL, deployed by a manual workflow (2026-12-07). Open: a domain of its own, the browser's warning about the Azure address, the demo switched on there (`Demo:Enabled`).
- 💡 **Unscheduled** - ideas with no milestone yet:
    - Seasons by the calendar, more seasons, falling leaves and a per-user off switch, as Twenty360 has them.
    - Snooze and due dates with a reminder.
    - A third sign-in provider (GitHub), and linking a second login to a signed-in user, so one person with Google and Microsoft is one user.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search in place of M2's simple one.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).

## 2. Done

Newest first, one dated line each. The line of what waits on review says what was validated; once a step is committed its line shrinks to what it was, since the commit holds the rest.

- 2026-12-09: M6, sharing, step 3 (0.1.11.0, waits on review; needs `sql\007-item-stars.sql`, which drops `Items.IsStarred`): `ItemStars`, a row for each user's star; `Item.IsStarred` reads the signed-in user's star, which the services load; whoever sees an item stars it, a viewer too, and a star changes nothing of the item; a member who leaves or is taken out loses the stars on what they do not see any more; the item's dialog says "Added by ..." on an item a member added and on every item of a project shared with the user. Validated: a build with no warnings, 189 tests (3 new in `SharingTests`), NDepend showing ND1407 alone, the script run on a version 6 database that held a starred and a plain item, where the star became the owner's, a second run is refused and deleting an item removes its stars, and on localhost with a second user seeded by SQL: the friend's star not shown to the viewer, the viewer's own star set in the list and shown in the dialog and on the Starred page, two rows stored for the one item, "Added by Friend" in a viewer's dialog and on an item the friend added to the developer's project, and no name on the developer's own item. Not checked: dark mode and a narrow screen, which this step changes nothing of.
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