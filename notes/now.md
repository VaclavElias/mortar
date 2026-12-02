# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-02: the repository holds the Blazor template, the conventions and these notes; nothing of Mortar itself is built.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Review and commit the conventions set up on 2026-12-02: `.editorconfig`, `.gitattributes`, `CLAUDE.md`, `AGENTS.md`, the two files under `.github`, the README and this folder.
- Add Bootstrap 6 Alpha 2 (yours to do); `wwwroot/lib/bootstrap` still holds the template's Bootstrap.
- Answer Q1 to Q7 in [plans/foundation.md](plans/foundation.md#open-questions): they settle the item fields, the labels, the solution split, the migrations and the tests before M1 starts.
- Say when the template clean-up (M0) should start; the Blazor code is untouched until then.

## 1. Roadmap

The milestone in hand first, then the next ones in the order I think they should go. The detail of each is in [plans/foundation.md](plans/foundation.md).

- 🟡 **M0, the ground** - a clean, empty app on the agreed conventions:
    - ✅ Conventions, AI instructions, commit rules and the notes folder (2026-12-02, waiting on your review).
    - ⏸ Bootstrap 6 Alpha 2 (yours).
    - ⬜ Template clean-up: remove Counter and Weather, the template's layout and CSS; a Mortar shell with the navigation.
- ⬜ **M1, items for one user** - the core, usable alone:
    - ⬜ EF Core with `IDbContextFactory`, SQLite locally and SQL Server, migrations per provider.
    - ⬜ Google sign-in on cookie authentication, `User` and `UserLogin` tables, Data Protection keys persisted.
    - ⬜ Items, projects and labels; an item in several projects.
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
- ⬜ **Hosting** - no milestone number, since it can happen any time after M1: Azure App Service with the Azure SQL free offer, a deployment workflow.
- 💡 **Unscheduled** - ideas with no milestone yet:
    - Snooze and due dates with a reminder.
    - A second sign-in provider (Microsoft, GitHub); the `UserLogin` table already allows it.
    - PostgreSQL as a third provider, for a cheap self-hosted setup.
    - Full-text search behind an interface.

## 2. Done

Newest first, one dated line each.

- 2026-12-02: Conventions and notes set up from the Stride Community Toolkit and Twenty360 patterns; README marks the features as planned. Validation: line endings and end of file checked on every touched file; no build needed, no code changed.
- 2026-12-02: Name chosen (Mortar), repository created, Blazor Web App template added on .NET 11.