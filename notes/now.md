# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-07: M1 is done and committed, with the changes from your review of step 7. Step 7.2, the refactors, is committed too. Step 7.3, the base component for cancellation, is committed too. The welcome page at `/` is committed (step 1 of the welcome page and the demo). The read-only guard (step 2) is committed too. The demo's content (step 3) and the way in to it (step 4) are committed too. Step 5, the README and the reduced plan, is committed too, which ends that piece of work. The cards page's layouts and its remembered view are committed too. The counts of open items in the sidebar are committed too, and Mortar is deployed to an Azure web app by a manual workflow. The version rule, the list's copy button and the changes for a narrow screen are committed too. Waiting on you: the cards dealt into columns. You can sign in, add items, open one to write its notes, mark them done, star and archive them, several at once, sort them into projects, label them and drag them between project cards; a visitor can look round a read-only demo.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Review and commit the cards dealt into columns (2026-12-07, version 0.1.3.0), with no script to run. Try a drag between cards and a card's add box, which I could not as the demo's visitor.
- Decide about NDepend's ND1407 on `Mortar.Domain`, which this change tipped over its threshold: the rule calls itself not actionable, and a domain model is concrete and depended on by design. I would switch it off in `Mortar.ndproj`, as ND2001 is; a suppression did not take.
- Still open from the cards page: which of the four layouts to keep and whether the menu stays.
- Hosting is yours to research (D14). The demo is off outside Development; `Demo:Enabled` switches it on where Mortar is hosted.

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
- ⬜ **M2, the card view and saved views**:
    - ⬜ The masonry card wall over the same query as the list.
    - ⬜ Saved views: a filter with a layout, list or cards.
    - ⬜ Keyboard shortcuts in the list.
- ⬜ **M3, sharing**:
    - ⬜ Project members with a role; visibility checked per project membership.
    - ⬜ An invitation by email address.
- ⬜ **M4, GitHub Issues**:
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- ✅ **The welcome page and the demo** - no milestone number (done 2026-12-07); what stayed open → [plans/welcome-and-demo.md](plans/welcome-and-demo.md):
    - ✅ Step 1, the welcome page at `/` and the inbox at `/inbox` (2026-12-06).
    - ✅ Step 2, read only: the guard in every changing service method (2026-12-06).
    - ✅ Step 3, the demo's content and its rebuild (2026-12-07).
    - ✅ Step 4, the way in and the shell (2026-12-07).
    - ✅ Step 5, the notes and the README (2026-12-07).
- ⏸ **Hosting** - no milestone number, since it can happen any time after M1; yours to research and decide.
- 💡 **Unscheduled** - ideas with no milestone yet:
    - Seasons by the calendar, more seasons, falling leaves and a per-user off switch, as Twenty360 has them.
    - Snooze and due dates with a reminder.
    - A second sign-in provider (Microsoft, GitHub); the `UserLogin` table already allows it.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search behind an interface.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).

## 2. Done

Newest first, one dated line each. The line of what waits on review says what was validated; once a step is committed its line shrinks to what it was, since the commit holds the rest.

- 2026-12-07: the cards page, at your request, waiting on review (0.1.3.0). The cards are dealt into columns, left to right and then again from the left, so a card that does not fit in the first row goes straight under the one above it and the gaps under short cards are gone; the order still reads across, the inbox first and the projects by name, and heights are not looked at. `CardGrid` sets them out, `CardColumns` holds how many go side by side in each layout at each width and deals them, and `BreakpointWatcher` tells the page the window's breakpoint from a small script, since only the browser knows the width; before it has, the old grid shows the same number side by side. The "Layout" button is hidden below `md`, where every layout is one card across. Validation: build with no warnings, 144 tests pass (none new: the test project does not reference `Mortar.Web`, where `CardColumns` is); in the browser against a throwaway database as the demo's visitor, eight cards: at 1700px four columns with Reading under Inbox, at 1400px three, at 1100px two, at 375px one with no "Layout" button, and "Narrow" at 1700px six columns with The cabin under Inbox; the columns followed each resize. NDepend's issue check reports 1 issue, ND1407 on `Mortar.Domain` (its distance from the main sequence reached 0.7): more of `Mortar.Web` uses the domain's types now. A suppression in `GlobalSuppression.cs` did not take for an assembly, so it waits on you. Not checked: a drag between cards in the new columns, a card's add box, Firefox and Safari, the first paint on a slow connection.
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