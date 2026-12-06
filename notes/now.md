# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-06: M1 is done and committed, with the changes from your review of step 7. Step 7.2 waits on you: the refactors R1 to R6 and slower ground leaves. The plan for a welcome page and a read-only demo is rewritten after your answers and waits on a "go". You can sign in, add items, open one to write its notes, mark them done, star and archive them, several at once, sort them into projects, label them and drag them between project cards.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Review and commit M1 step 7.2 (2026-12-06), with no script to run: the refactors R1 to R6 and the slower ground leaves; see the first line of Section 2. Nothing should look or behave differently, with two exceptions that are yours to judge. The box that names or renames a view on the cards page is now the same `NameBox` as in the sidebar, so its Cancel is a cross and Escape closes it. And the question before a delete in the sidebar is laid out by the shared `ConfirmDelete`: it looked the same in my check, with the buttons under the text.
- The ground leaves on the sign-in page now take about twice as long as before. Say how it looks.
- The welcome page and the demo have a plan: [plans/welcome-and-demo.md](plans/welcome-and-demo.md). Rewritten on 2026-12-06 after your answers to Q16 to Q21: the sign-in page becomes the welcome page at `/`, the inbox moves to `/inbox`, and the demo is one read-only user that every visitor shares. Q22 to Q25 there are small and each has a planned answer; say "go" and I start with step 1, the welcome page.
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
    - 🟡 Step 7.2, the refactors R1 to R6 and slower ground leaves (2026-12-06, waiting on your review).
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
- ⏸ **The welcome page and the demo** - no milestone number; planned in [plans/welcome-and-demo.md](plans/welcome-and-demo.md), waiting on a "go".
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

- 2026-12-06: M1 step 7.2, waiting on review. Refactors with no change of behaviour: the top row of the cards page is `ViewTabs` and that of a project's page `ProjectHeader`, each doing its own rename and delete through the service; the bar of the selection is `ItemListBar`; `ConfirmDelete` and `LabelBadge` replace five alerts and five badges; `LabelGroups` gives the "Labels of ..." groups to the list and the dialog. `ItemService` stays whole (R7) and NDepend's remark on its size is suppressed with the reason. The ground leaves of the sign-in page take about 56 seconds each way, twice as long. Validation: build with no warnings, 70 tests pass (53 against LocalDB), NDepend's issue check reports 0 issues; in the browser at 1280px, light mode: a project renamed and its delete question opened and cancelled from its page, the delete question in the sidebar, select all, Done and Clear in the bar, a label deleted from the box above a list, a view added, given a project, renamed and deleted from the cards page. The first run failed on two components sharing a key with a sibling, which is fixed and noted in the instruction file. Not checked: dark mode, 375px, the bar on the Archive page, "Add to project" in the bar, the item dialog's label groups with an item in two projects, the leaves' new pace by eye.
- 2026-12-06: M1 step 7.1: NDepend set up (`Mortar.ndproj` tracked, `GlobalSuppression.cs`, ND2001 off) and its issues brought from 25 to 7; private static fields renamed to `_camelCase`; the item dialog gives up the focus when it closes; the ground leaves roam half the page's width; the M1 plan reduced.
- 2026-12-06: M1 step 7: the item dialog with Markdown notes (`MarkdownRenderer`, Markdig), and the bar that acts on several selected rows. M1 accepted.
- 2026-12-06: M1 steps 6.2 and 6.3: coloured label icons in the sidebar; leaves carried across the sign-in page, their number in configuration.
- 2026-12-05: M1 steps 6 and 6.1: labels per project with a colour (`sql/003-label-colours.sql`), the filter and the box that edits them, a page per label name, a label dragged onto a row, three ways to show labels on a card.
- 2026-12-05: M1 steps 5 to 5.4: projects, the cards page with drag between cards, views, a colour per project, the user's main colour (`sql/002-views-colours-settings.sql`), one header row for every page, the sidebar's row menus.
- 2026-12-05: M1 steps 4 to 4.2: items in the inbox with done, star and archive; Mortar's palette over Bootstrap 6; the autumn season.
- 2026-12-05: M1 steps 1 to 3: the solution split and the tests, the schema (`sql/001-initial.sql`) with the entities and `MortarDbContext`, Google sign-in on cookie authentication with the secret in Azure Key Vault.
- 2026-12-04: M0: the template cleaned up, the Mortar shell on Bootstrap 6, the light and dark switch; Q1 to Q15 answered over these days and recorded as decisions in [plans/foundation.md](plans/foundation.md).
- 2026-12-02: Name chosen (Mortar), repository created on .NET 11, conventions and notes set up.