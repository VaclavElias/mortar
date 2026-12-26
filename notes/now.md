# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-26: M0, M1, M2 and M6 are finished, and so are the welcome page and the demo. M3 is in hand: its steps 1 to 7 and 9 are committed, step 10 is left, and saved searches went from it to M7; what you asked for after step 9 is committed too, a change that shows in your other windows and an add box that keeps what you type; two ideas of yours after that, a refresh button on the cards page and an add box that previews the item, are built and wait on your review. You can sign in with Google or Microsoft, add items, open one to write its notes, mark them done, star, archive and delete them, several at once, sort them into projects, label them, search them, arrange the project cards as you like and share a project; a visitor can look round a read-only demo. Mortar runs on an Azure web app.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- ⏸ **The add box's last gap, your word** (left from 0.2.13.0, which is committed). A letter typed before the emptied box is back from the server, one trip there and back, is still lost: a tool that types with no pause after Enter lost the first letter, a person's pace did not, even with the store held up for eight seconds. Closing the gap takes a script in the page that empties the box in the browser. Not built.
- ⏸ **A refresh button on the cards page, and an add box that previews the item: built, for your review** (0.2.14.0, no script). What was built, checked and chosen is in [plans/m3-rework.md](plans/m3-rework.md#refresh-and-preview-on-2026-12-26).
    - The refresh button is the round arrow beside "Layout". It shows the cards as a fresh visit would: everything is read again, what waited behind "new items" comes in, the done items go below the open ones, and the sidebar reads again with it. What you typed in an add box stays. It is for what nothing tells the window: a change made through another copy of the app, your local build beside the hosted site, or by somebody else in a shared project.
    - The preview under an add box, in a list, on a card and in "New item": once the text goes on with a list, the title stands on a line of its own and each entry on a line under it, with a bullet for `: -` and a box for `: []`, ticked where you typed `[x]`. It is drawn as the item's notes will be, so bold and a link show too.
    - Moved for it: the notes are drawn by one new component, `ItemNotes`, for the dialog and the preview alike, and the styles of `ItemDialog.razor.css` went to it unchanged, so that file is deleted.
    - Checked: a build with no warnings, 490 tests (487 before), NDepend with the accepted issue alone, and the browser on a database of the session's own, dropped afterwards: two copies of the app on the one database for the refresh, light and dark, and a narrow screen. Not checked: Firefox, the hosted database, the deployment, a shared project with two users.
    - 💡 Not built: the same button on the lists. A list does not hear a refresh yet; small to add.

## 1. Roadmap

The milestone in hand first, then the next ones in the order I think they should go, and last the finished ones, a line each: their steps are in [Done](#2-done). The detail of each is in [plans/foundation.md](plans/foundation.md).

- 🟡 **M3, cards you arrange and refactoring round 3** → [plans/m3-rework.md](plans/m3-rework.md); the masonry card wall stays dropped, and there is no step 8, saved searches having gone to M7:
    - ✅ Step 1, edits protected: notes are not overwritten, a conflict is shown, "Saved" is true (2026-12-25; `sql\008-item-version.sql`).
    - ✅ Step 2, tests that upgrade a database and run two changes at once (2026-12-25).
    - ✅ Step 3, the board holds each item once, so a tick shows on every card (2026-12-25).
    - ✅ Step 3a, the projects' layout: `Mortar.Core` for what needs no database, and folders by area (2026-12-25).
    - ✅ Step 4, every card stays in the column and the place you give it, for each number of columns (2026-12-25; `sql\009-card-arrangements.sql`).
    - ✅ Step 5, read models for the lists and the dialog, how a change ended, and the caller set at the edge (2026-12-25).
    - ✅ Step 6, an item's place in a project and its labels there, kept by the database (2026-12-25; `sql\010-item-placements.sql`).
    - ✅ Step 7, when an item was done and archived, and deleting one (2026-12-26; `sql\011-item-times.sql`).
    - ✅ Step 9, a page takes a change in place, and a list keeps only the answer to its last load (2026-12-26).
    - ✅ After step 9 and no step of the plan: a change shows in your other windows, the first piece of live pages, and the add box keeps what you type (2026-12-26).
    - 🟡 Two ideas of yours, no steps of the plan either: a refresh button on the cards page, and an add box that previews the title and each entry on a line: built, wait on your review (2026-12-26; 0.2.14.0, no script).
    - ⬜ Step 10, the instruction file cut down, and a look at the whole; last, so that it describes what is finished.
    - 💡 Later, with a plan of its own: telling somebody else who sees a shared project of a change, and a second instance of the app.
- ⬜ **M4, GitHub Issues** - needs nothing of sharing: a project is linked by its owner:
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- 💡 **M7, later** - what has no date yet, in no order but for the first, which is decided in detail:
    - Saved searches, moved here by you from M3, where they were step 8 (2026-12-26), there having been no need for one so far: a search kept under a name and listed in the sidebar, and one started on a project's page keeps that project by its id. Decided as R11 in [plans/m3-rework.md](plans/m3-rework.md#search-and-the-database); it adds a table, `SavedSearches`.
    - Snooze and due dates with a reminder.
    - A third sign-in provider (GitHub), and linking a second login to a signed-in user, so one person with Google and Microsoft is one user.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search in place of M2's simple one.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).
- ✅ **Finished:**
    - M0, the ground: a clean, empty app on the agreed conventions (2026-12-04).
    - M1, items for one user (2026-12-06); what stayed open → [plans/m1-items.md](plans/m1-items.md).
    - M2, everyday use: search with its filters, "New item", the hint of notes, the sidebar's counts, the keys of a list (2026-12-25).
    - M6, sharing, brought forward by you (2026-12-09); what stayed open → [plans/m6-sharing.md](plans/m6-sharing.md).
    - The welcome page and the demo, no milestone number (2026-12-07); what stayed open → [plans/welcome-and-demo.md](plans/welcome-and-demo.md).

## 2. Done

Newest first and short: when each milestone and step landed, with its version and its script. What a piece of work did is in its commit, and how the code stands is in the [instruction file](../.github/copilot-instructions.md). Work that waits on your review is in Section 0, with what was checked; once it is committed it is a line here.

- 2026-12-26 - After step 9: a change shows in the user's other windows (`ChangeRelay`), and an add box is emptied before its item is stored (0.2.13.0).
- 2026-12-26 - M3 step 9, a page takes a change in place: a row and a card's item keep their place, and a list keeps only the answer to its last load (0.2.12.0).
- 2026-12-26 - M3 step 7, times and deleting (0.2.11.0; `sql\011-item-times.sql`), and three small changes after it (0.2.11.1). Saved searches moved to M7. The hosted database has every script up to 011.
- 2026-12-25 - M3 steps 1 to 6, with 3a (0.2.3.0 to 0.2.10.0; `sql\008-item-version.sql`, `sql\009-card-arrangements.sql`, `sql\010-item-placements.sql`).
- 2026-12-25 - M2 finished (0.2.0.0): the keys of a list and a project's colour in the sidebar. After it: filters in the search (0.2.1.0), a title and its notes typed in one line (0.2.2.0), a change that outlives its page (0.2.2.2).
- 2026-12-23 - "Save" in the item's dialog (0.1.19.3).
- 2026-12-18 - Bootstrap compiled from its Sass, thirteen colours and the theme preview; the third refactoring round; the about and the account page; the density of rows; the export and import of items; the seasons (0.1.14.0 to 0.1.19.2).
- 2026-12-09 - M6, sharing (0.1.9.0 to 0.1.11.0; `sql\005-sharing.sql`, `sql\006-invitations.sql`, `sql\007-item-stars.sql`); sign-in with a personal Microsoft account (0.1.8.0); the spinner, the hint of notes and a refactoring (0.1.13.0).
- 2026-12-07 - The first steps of M2: search, "New item" and the order of the cards (0.1.7.0; `sql\004-project-positions.sql`). The welcome page and the demo. The deployment to Azure by a workflow run by hand, and the version with four numbers.
- 2026-12-06 - M1, items for one user (`sql\001-initial.sql` to `sql\003-label-colours.sql`).
- 2026-12-04 - M0, the ground: the Mortar shell on Bootstrap 6; Q1 to Q15 answered and kept as decisions in [plans/foundation.md](plans/foundation.md).
- 2026-12-02 - The name, the repository on .NET 11, the conventions and the notes.

Left as it is by your decision, and written nowhere else:

- On a narrow screen the page behind a dialog can scroll (2026-12-07).
- Firefox has neither the cross in the search box nor the event that ends a search with it (2026-12-07).
- The four card layouts stay, to be tried longer (2026-12-07).
- The import always adds and matches nothing with what is there; a label it makes gets the default colour (2026-12-18).
- Escape stores what is typed in an item's dialog, as every other way of closing it does (2026-12-25).
- The footer keeps the "v" before the version (2026-12-25).