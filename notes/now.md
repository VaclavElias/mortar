# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-04: the template is cleaned up and the Mortar shell is built on Bootstrap 6; Q1 to Q7 are answered and recorded as decisions. No data, no sign-in yet.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Look at the shell (2026-12-04) and say whether you like it: the top bar with search, the sidebar, the drawer below 1024px. Decision D22 in [plans/foundation.md](plans/foundation.md).
- Answer Q8 and Q9 in [plans/foundation.md](plans/foundation.md#open-questions): how an item leaves the inbox, and what the inbox's labels are.
- `libman.json` names `wwwroot/lib/bootstrap6/` as the destination, while the files are in `wwwroot/lib/bootstrap`; a restore would create a second copy. Yours to align.
- Remove `wwwroot/lib/bootstrap5` and its commented line in `App.razor` when you no longer want it; nothing references it.
- Say go for the M1 plan (`plans/m1-items.md`): the solution split, the SQL scripts, the sign-in, the entities.
- Hosting is yours to research (D14).

## 1. Roadmap

The milestone in hand first, then the next ones in the order I think they should go. The detail of each is in [plans/foundation.md](plans/foundation.md).

- 🟡 **M0, the ground** - a clean, empty app on the agreed conventions:
    - ✅ Conventions, AI instructions, commit rules and the notes folder (2026-12-02, reviewed and committed).
    - ✅ Bootstrap 6 Alpha 2 (yours, 2026-12-04).
    - 🟡 Template clean-up and the Mortar shell (2026-12-04, waiting on your verdict).
- ⬜ **M1, items for one user** - the core, usable alone:
    - ⬜ The M1 plan, with the solution split.
    - ⬜ EF Core with `IDbContextFactory` on LocalDB; the schema as hand-written SQL scripts.
    - ⬜ A test project on LocalDB.
    - ⬜ Google sign-in on cookie authentication, `User` and `UserLogin` tables, Data Protection keys persisted.
    - ⬜ Items, projects and labels; the inbox as a project; an item in several projects.
    - ⬜ The list view: inbox, archive, star, bulk select, a filter by project and label.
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
- ⏸ **Hosting** - no milestone number, since it can happen any time after M1; yours to research and decide.
- 💡 **Unscheduled** - ideas with no milestone yet:
    - Snooze and due dates with a reminder.
    - A second sign-in provider (Microsoft, GitHub); the `UserLogin` table already allows it.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search behind an interface.
    - A light and dark switch; the shell follows the system setting today.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).

## 2. Done

Newest first, one dated line each.

- 2026-12-04: Template cleaned up (Counter, Weather, the template's layout and CSS removed) and the Mortar shell built on Bootstrap 6: `MainLayout`, `NavMenu`, an `Icon` component, an empty inbox page. Validation: build with no warnings; checked in the browser at desktop width and at 375px, drawer opened and closed; dark mode not looked at.
- 2026-12-04: Q1 to Q7 answered and recorded as D9 and D14 to D21; the inbox became a project (D16) and labels moved to the project (D17).
- 2026-12-02: Conventions and notes set up from the Stride Community Toolkit and Twenty360 patterns; README marks the features as planned. Validation: line endings and end of file checked on every touched file; no build needed, no code changed.
- 2026-12-02: Name chosen (Mortar), repository created, Blazor Web App template added on .NET 11.