# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-05: M1 is under way. Steps 1 to 5 are committed; the changes from your review of step 5 are built and wait on you. You can sign in, add items, mark them done, star and archive them, sort them into projects and drag them between project cards; labels come next.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- Review and commit the changes from your review of step 5 (2026-12-05): done items last, the add box and archive button on a card, primary constructors in the code-behind files. Then say go for step 6.
- Three proposals wait for a yes or a change, each with a new SQL script: views that group projects for the cards page (All, Home, Work), a colour per project for its card, and a default button colour per user. They are in the M1 plan under "Proposed after step 5".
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
    - ✅ Step 2, the schema as a hand-written SQL script, the entities and the `DbContext` on LocalDB (2026-12-05).
    - ✅ Step 3, Google sign-in on cookie authentication, the inbox at first sign-in, Data Protection keys persisted (2026-12-05).
    - ✅ Step 4, items in the inbox: quick add, the list, done, star, archive, the Starred and Archive pages (2026-12-05).
    - ✅ Step 4.1, Mortar's colours: eight London autumn colours over Bootstrap's roles, two of them extra themes (2026-12-05).
    - ✅ Step 4.2, seasons: the autumn scene behind the sign-in page, a footer strip in the shell, a favicon (2026-12-05).
    - ✅ Step 5, projects: create, rename, delete; an item in several projects; a first cards page with drag between projects (2026-12-05).
    - 🟡 Step 5.1, the changes from your review of step 5 (2026-12-05, waiting on your review).
    - ⬜ Step 6, labels per project, with the label filter.
    - ⬜ Step 7, the item dialog and bulk actions.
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
    - Seasons by the calendar, more seasons, movement (falling leaves) and a per-user off switch, as Twenty360 has them.
    - Snooze and due dates with a reminder.
    - A second sign-in provider (Microsoft, GitHub); the `UserLogin` table already allows it.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search behind an interface.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).

## 2. Done

Newest first, one dated line each.

- 2026-12-05: M1 step 5.1, from the maintainer's review of step 5: every list and every card has its done items below the open ones, and a ticked item stays in place until the list is next loaded; a card has an add button beside its count that opens a box capturing into that project (several cards can have theirs open, Escape closes one), an archive button on each item and less padding; the projects menu says an item can be in several; the four code-behind files take their services through a primary constructor; a blank line follows every `CreateDbContextAsync`. Dragging moves an item, as built, and the cards stay on Bootstrap's grid: both accepted. Validation: build with no warnings, 35 tests pass (29 against LocalDB). In the browser at 800px, against a throwaway database: three items added from the Inbox card's box, one ticked (it stayed, and was last after a reload, in the inbox list too), one archived from the card, Escape closing the box, the card in dark. Not checked: the hint on the projects menu, the project page and the sidebar after the constructor change beyond the build, the 375px width.
- 2026-12-05: M1 step 5: `ProjectService` (list, create with the default labels, rename, delete with lonely items going back to the inbox, the board); `ItemService` captures into a project, lists a project and adds, removes and moves an item between projects under the inbox rule (D23); projects in the sidebar with "New project"; the project page with rename and delete; a projects menu and project chips on every item row; `/cards`, every project as a card, an item dragged from one card to another with the browser's own drag events; `GlobalUsings.cs` in the services, web and test projects. Validation: build with no warnings, 34 tests pass (28 against LocalDB). In the browser at 1024px, against a throwaway database: two projects created, an item put in a project from its menu, an item dragged from the Inbox card to a project card, a project renamed (the sidebar followed) and deleted (its item came back to the inbox), the cards page in light and dark. Not checked: the 375px width, a touch screen (dragging does not work there), Firefox and Safari, the chip of a second project on a row.
- 2026-12-05: M1 step 4.2: a season, after Twenty360's seasonal themes but small: `Season:Current` in configuration (set to `Autumn`), `data-season` on `<html>`, `wwwroot/seasons/autumn.css`, and `SeasonArt` showing the artwork in `Components/Seasons`: a sun (in dark the moon with craters, and stars over the whole page), hills, trees and leaves behind the sign-in page, and a 4rem strip that stays at the bottom of the shell. `favicon.svg`: a sun over two hills that read as an M. Validation: build with no warnings; in the browser, against a throwaway database, the sign-in page and the inbox at 1024px in light and dark. The tests were not rerun: no service changed. Not checked: the 375px width, `Season:Current` set to `None`, the favicon in a real browser tab.
- 2026-12-05: M1 step 4.1: `wwwroot/palette.css` gives Mortar its colours over the shipped Bootstrap 6: primary orange, accent lime, success green, danger red, warning gold, info sky blue, with slate and brick as the extra `theme-slate` and `theme-brick`; secondary and inverse stay Bootstrap's. Compiling Bootstrap's Sass was tried and dropped: it compiles with Dart Sass 1.95 or later, but the output lacks the `--bs-` prefix, which needs a PostCSS step. Validation: build with no warnings; in the browser, against a throwaway database, all ten themes as solid, outline, subtle and text buttons in light and dark, and the inbox page in both. The tests were not rerun: no C# changed. Not checked: the sign-in page and the 375px width. Open: white text on the orange and green solid buttons has about 3:1 contrast.
- 2026-12-05: M1 step 4: `ItemService` (capture into the inbox, the inbox, starred and archive lists, done, star, archive), the `ItemList` component with a quick-add box, the Inbox, Starred and Archive pages, and a cookie whose user is gone is rejected. Validation: build with no warnings, 23 tests pass (17 against LocalDB, through `MORTAR_TEST_SQL_SERVER`). In the browser, against a throwaway database: three items added, one marked done, one starred, one archived and moved back, the state kept after a reload, at desktop and 375px width, in light and dark; a deleted user's cookie lands on the sign-in page.
- 2026-12-05: M1 step 3: cookie sign-in with Google, the secret from Azure Key Vault, `/auth/sign-in`, `/auth/sign-out` and the development `/auth/dev-sign-in`; `UserService` creating the user, the login and the inbox with four default labels; `CurrentUser` and `MortarPrincipal`; Data Protection keys in the database; the sign-in page and the user menu; every page requires a signed-in user. Validation: build with no warnings, 14 tests pass (8 against LocalDB). In the browser, against a throwaway database: an anonymous visit lands on the sign-in page, the development sign-in reaches the inbox, the user menu and sign-out work, light and dark both checked, the vault secret was read and `/auth/sign-in` redirects to Google. The maintainer then signed in with Google and with the development sign-in on the development database: both users are stored and the avatar shows. Not verified: the 375px width.
- 2026-12-05: `sql/001-initial.sql` sets `QUOTED_IDENTIFIER` on, which `sqlcmd` needs for the filtered index.
- 2026-12-05: M1 step 2: `sql/001-initial.sql` (nine tables), the five entities, `MortarDbContext` with a UTC time convention, `AddMortarServices` taking the connection string, `ConnectionStrings:Mortar` for development, and a test fixture that builds a LocalDB database from the scripts. Validation: build with no warnings, 8 tests pass (4 of them against LocalDB: every entity written and read back, the second inbox refused, a project delete cascading, the schema version), the test database dropped afterwards. The script was not run on a development database and the app was not started.
- 2026-12-05: M1 step 1: the web project renamed to `Mortar.Web`; `Mortar.Domain`, `Mortar.Infrastructure`, `Mortar.Services` and `tests/Mortar.Tests` added; `Directory.Build.props` and `global.json`. Validation: build with no warnings, 2 tests pass, the app runs under the new name with its styles.
- 2026-12-05: Q10 to Q15 answered; Google's secret goes to Azure Key Vault, loaded as Twenty360 does.
- 2026-12-04: M1 plan written ([plans/m1-items.md](plans/m1-items.md)); Q8 and Q9 answered and recorded as D23 and D24.
- 2026-12-04: Light and dark switch added (`theme.js`, D26) and the shell's own CSS replaced by Bootstrap 6 classes where one exists (D25). Validation: build with no warnings; both modes checked in the browser at 1280px, the choice survives a reload; the drawer was not rechecked after the change.
- 2026-12-04: Template cleaned up (Counter, Weather, the template's layout and CSS removed) and the Mortar shell built on Bootstrap 6: `MainLayout`, `NavMenu`, an `Icon` component, an empty inbox page. Validation: build with no warnings; checked in the browser at desktop width and at 375px, drawer opened and closed; dark mode not looked at.
- 2026-12-04: Q1 to Q7 answered and recorded as D9 and D14 to D21; the inbox became a project (D16) and labels moved to the project (D17).
- 2026-12-02: Conventions and notes set up from the Stride Community Toolkit and Twenty360 patterns; README marks the features as planned. Validation: line endings and end of file checked on every touched file; no build needed, no code changed.
- 2026-12-02: Name chosen (Mortar), repository created, Blazor Web App template added on .NET 11.