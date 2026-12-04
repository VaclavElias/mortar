# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-05: M1 is under way. Step 1, the solution split, is committed; step 2, the schema and the model, is built and waits on your review. Nothing reads or writes data yet, and there is no sign-in.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Review and commit M1 step 2 (2026-12-05): `sql/001-initial.sql`, the entities, `MortarDbContext`, the connection string, the database tests. Then say go for step 3.
- Create your development database and run the script on it; the commands are in [plans/m1-items.md](plans/m1-items.md#schema). The app starts without it, but step 3 needs it.
- For step 3 of M1: create a Google OAuth client and an Azure Key Vault (yours), with the secret in the vault as `Authentication--Google--ClientSecret`.
- Hosting is yours to research (D14).

## 1. Roadmap

The milestone in hand first, then the next ones in the order I think they should go. The detail of each is in [plans/foundation.md](plans/foundation.md).

- ✅ **M0, the ground** - a clean, empty app on the agreed conventions (done 2026-12-04):
    - ✅ Conventions, AI instructions, commit rules and the notes folder.
    - ✅ Bootstrap 6 Alpha 2 (yours).
    - ✅ Template clean-up and the Mortar shell, accepted; the light and dark switch.
- 🟡 **M1, items for one user** - the core, usable alone → [plans/m1-items.md](plans/m1-items.md):
    - ✅ The M1 plan, with Q10 to Q15 settled (2026-12-05).
    - ✅ Step 1, the solution split and the test project (2026-12-05).
    - 🟡 Step 2, the schema as a hand-written SQL script, the entities and the `DbContext` on LocalDB (2026-12-05, waiting on your review).
    - ⬜ Step 3, Google sign-in on cookie authentication, `User` and `UserLogin` tables, Data Protection keys persisted.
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
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).

## 2. Done

Newest first, one dated line each.

- 2026-12-05: M1 step 2: `sql/001-initial.sql` (nine tables), the five entities, `MortarDbContext` with a UTC time convention, `AddMortarServices` taking the connection string, `ConnectionStrings:Mortar` for development, and a test fixture that builds a LocalDB database from the scripts. Validation: build with no warnings, 8 tests pass (4 of them against LocalDB: every entity written and read back, the second inbox refused, a project delete cascading, the schema version), the test database dropped afterwards. The script was not run on a development database and the app was not started.
- 2026-12-05: M1 step 1: the web project renamed to `Mortar.Web`; `Mortar.Domain`, `Mortar.Infrastructure`, `Mortar.Services` and `tests/Mortar.Tests` added; `Directory.Build.props` and `global.json`. Validation: build with no warnings, 2 tests pass, the app runs under the new name with its styles.
- 2026-12-05: Q10 to Q15 answered; Google's secret goes to Azure Key Vault, loaded as Twenty360 does.
- 2026-12-04: M1 plan written ([plans/m1-items.md](plans/m1-items.md)); Q8 and Q9 answered and recorded as D23 and D24.
- 2026-12-04: Light and dark switch added (`theme.js`, D26) and the shell's own CSS replaced by Bootstrap 6 classes where one exists (D25). Validation: build with no warnings; both modes checked in the browser at 1280px, the choice survives a reload; the drawer was not rechecked after the change.
- 2026-12-04: Template cleaned up (Counter, Weather, the template's layout and CSS removed) and the Mortar shell built on Bootstrap 6: `MainLayout`, `NavMenu`, an `Icon` component, an empty inbox page. Validation: build with no warnings; checked in the browser at desktop width and at 375px, drawer opened and closed; dark mode not looked at.
- 2026-12-04: Q1 to Q7 answered and recorded as D9 and D14 to D21; the inbox became a project (D16) and labels moved to the project (D17).
- 2026-12-02: Conventions and notes set up from the Stride Community Toolkit and Twenty360 patterns; README marks the features as planned. Validation: line endings and end of file checked on every touched file; no build needed, no code changed.
- 2026-12-02: Name chosen (Mortar), repository created, Blazor Web App template added on .NET 11.