# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-06: M1 is done and committed, with the changes from your review of step 7. Step 7.2, the refactors, is committed too. Step 7.3, the base component for cancellation, is committed too. Step 1 of the welcome page and the demo waits on you: the welcome page at `/` and `/sign-in`, and the inbox at `/inbox`. You can sign in, add items, open one to write its notes, mark them done, star and archive them, several at once, sort them into projects, label them and drag them between project cards.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Review and commit step 1 of the welcome page and the demo (2026-12-06), with no script to run; see the first line of Section 2. Yours to judge by eye: the two lines above the card (Q23), their size, and the card on a phone. Bookmarks to `/` still work for a signed-in user: they go on to `/inbox`.
- The ground leaves behind the welcome page now take about twice as long as before. Say how it looks.
- The welcome page and the demo: [plans/welcome-and-demo.md](plans/welcome-and-demo.md). Step 1 is built; steps 2 to 5 (the read-only guard, the demo's content, the way in, the notes) follow on your "go" after the review. Q22 to Q25 there each have a planned answer, which I follow unless you say otherwise.
- Hosting is yours to research (D14).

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
- 🟡 **The welcome page and the demo** - no milestone number; the plan is [plans/welcome-and-demo.md](plans/welcome-and-demo.md):
    - 🟡 Step 1, the welcome page at `/` and the inbox at `/inbox` (2026-12-06, waiting on your review).
    - ⬜ Step 2, read only: the guard in every changing service method.
    - ⬜ Step 3, the demo's content and its rebuild.
    - ⬜ Step 4, the way in and the shell.
    - ⬜ Step 5, the notes.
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

- 2026-12-06: the welcome page and the demo, step 1, waiting on review. `SignIn.razor` is `Welcome.razor`, at `/` and `/sign-in`: a heading and a line above the card, which keeps the name and the buttons; a description and Open Graph tags in the head; a signed-in user is sent on to the return address or the inbox. The card moved from `SignInLayout` into the page, so the words can stand above it. `Home.razor` is `Inbox.razor` at `/inbox`, and the links and redirects to the inbox follow. `LocalUrlOrHome` is `LocalUrlOrInbox` and takes `/` for the inbox; signing out goes to `/`. Validation: build with no warnings, 70 tests pass (53 against LocalDB), NDepend's issue check reports 0 issues; over HTTP: `/` and `/sign-in` answer 200 signed out, `/inbox` and `/cards` send to `/sign-in` with the return address, and signed in `/` and `/sign-in` send to `/inbox`, a return address to its page, and an address off the site to `/inbox`; in the browser: the page at 1280px in light and dark and at 375px with the error message, the development sign-in with a return address, the inbox links of the brand, the sidebar, the inbox card and the "not found" page, and sign-out landing on `/`. After the maintainer's first look the same day: the card is centred under the words (a `vstack` stretches by itself, so a box of a fixed width needs `align-self-center`), the theme switch is out of the flow so the block is centred in the whole height, and the space above the name in the card equals the space below it; measured at 1280 by 800: both centred at 640 and 400, the three gaps of the card 32px each, and at 375px no sideways scroll. After a second look: the heading's box starts at the top of its capitals (`text-box-trim`), so the space seen above the words equals the space under the card, 225.8px each at 1280 by 800; Firefox has no `text-box-trim` yet and shows the block a few pixels lower. Not checked: Google's own sign-in, which this session cannot do, and how a shared link's preview looks.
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