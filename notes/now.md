# Now

The one page to open first. Section 0 is what waits on you, Section 1 is the roadmap by milestone, Section 2 is what is done. Everything deeper is a link. Updated 2026-12-26: M0, M1, M2, M3 and M6 are finished, and so are the welcome page and the demo. The schema is one script since 2026-12-26, which waits on your review with one statement for the hosted database. M4 and M5 wait: you test the app and refine it first. Saved searches went from M3 to M7. You can sign in with Google or Microsoft, add items, open one to write its notes, mark them done, star, archive and delete them, several at once, sort them into projects, label them, search them, arrange the project cards as you like and share a project; a visitor can look round a read-only demo. Mortar runs on an Azure web app.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- ⏸ **The add box's last gap, your word** (left from 0.2.13.0, which is committed). A letter typed before the emptied box is back from the server, one trip there and back, is still lost: a tool that types with no pause after Enter lost the first letter, a person's pace did not, even with the store held up for eight seconds. Closing the gap takes a script in the page that empties the box in the browser. Not built.
- ⏸ **One script for the whole schema: for your review, and one statement for the hosted database** (0.3.1.1).
    - What changed. `sql\001-initial.sql` holds the whole schema as it stands, and the ten scripts after it are out of the folder; they are in the repository's history. A new database is an empty database and that one script, and the README's "Run it" gives the two commands. A later change is `002-...`, as before.
    - Yours to do, once, before a script 002 is ever run: the hosted database has this schema already and eleven rows in `SchemaVersions`, where a database built now has one. Only the scripts read that table, so the app runs either way. This takes the ten rows away and refuses a database that is not at the old version 11:

      ```sql
      SET XACT_ABORT ON;

      IF (SELECT COUNT(*) FROM dbo.SchemaVersions) <> 11 OR (SELECT MAX(Version) FROM dbo.SchemaVersions) <> 11
          THROW 50000, N'This database is not at the old version 11: nothing was changed.', 1;

      DELETE FROM dbo.SchemaVersions WHERE Version > 1;
      ```

    - How the schema is known to be the same. A database built from the eleven scripts and one built from the new script were listed object by object from the catalogue, 162 lines each: every table, column with its type, identity, default, check, index, key and foreign key with what it cascades. They differ in one thing, the order of the columns in `Items` and `Projects`, which the new script writes in a readable order and which nothing depends on: EF Core, the tests and the scripts name their columns.
    - The tests. `UpgradeTests` start from a database at version 1 that holds rows (`version-1-data.sql`, `Version1Data`): the rows that `version-7-data.sql` became through scripts 008 to 011, compared row by row, and one more, a view arranged for two columns, since the file had no row of that kind and is not to change once a script 002 is there. The tests of scripts 008 to 011 went with their scripts, and the summary of `UpgradeTests` says in words how a script's own tests are written. New: the first script, failing part of the way, leaves nothing of itself; every script refuses a second run, the first included. 481 tests, where there were 490: fifteen in that class are six.
    - Checked: a build with no warnings, 481 tests, NDepend with the accepted issue alone and the format of every changed file. The README's two commands with `sqlcmd` against a database of the session's own, with and without `-I`; a second run refused; the statement above on a database built the old way, which left the first row with its day, refused a second run and refused a database built the new way; the script with a table in its way, where fourteen tables would stay without its transaction and none stayed with it. Every database of the session's is dropped.
    - Not checked: nothing was run against the hosted database, nor against LocalDB by its name `(localdb)\MSSQLLocalDB`, which the session reaches by its pipe alone. Not in a browser: the app is as it was but for its version.
    - With it: the README and the instruction file say that the Key Vault is off unless user secrets switch it on, as you set it up.

## 1. Roadmap

The milestone in hand first, then the next ones in the order I think they should go, and last the finished ones, a line each: their steps are in [Done](#2-done). The detail of each is in [plans/foundation.md](plans/foundation.md).

- 🟡 **Now: using the app and refining it** - the maintainer tests Mortar and asks for what makes it friendlier to use, a piece at a time; M4 and M5 wait for that (his word, 2026-12-26).
- ⬜ **M4, GitHub Issues** - needs nothing of sharing: a project is linked by its owner:
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- 💡 **M7, later** - what has no date yet, in no order but for the first, which is decided in detail:
    - Saved searches, moved here by you from M3, where they were step 8 (2026-12-26), there having been no need for one so far: a search kept under a name and listed in the sidebar, and one started on a project's page keeps that project by its id. Decided as R11 in [plans/m3-rework.md](plans/m3-rework.md#saved-searches-for-m7); it adds a table, `SavedSearches`.
    - Live pages for others: telling somebody else who sees a shared project of a change, and a second instance of the app; with a plan of its own → [plans/m3-rework.md](plans/m3-rework.md#later-live-pages).
    - Snooze and due dates with a reminder.
    - A third sign-in provider (GitHub), and linking a second login to a signed-in user, so one person with Google and Microsoft is one user.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search in place of M2's simple one.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough (Q9).
- ✅ **Finished:**
    - M0, the ground: a clean, empty app on the agreed conventions (2026-12-04).
    - M1, items for one user (2026-12-06); what stayed open → [plans/m1-items.md](plans/m1-items.md).
    - M2, everyday use: search with its filters, "New item", the hint of notes, the sidebar's counts, the keys of a list (2026-12-25).
    - M3, cards you arrange and refactoring round 3 (2026-12-26); the masonry card wall stays dropped, and saved searches went to M7; what stayed open → [plans/m3-rework.md](plans/m3-rework.md).
    - M6, sharing, brought forward by you (2026-12-09); what stayed open → [plans/m6-sharing.md](plans/m6-sharing.md).
    - The welcome page and the demo, no milestone number (2026-12-07); what stayed open → [plans/welcome-and-demo.md](plans/welcome-and-demo.md).

## 2. Done

Newest first and short: when each milestone and step landed, with its version and its script. What a piece of work did is in its commit, and how the code stands is said beside the code, which the [instruction file](../.github/copilot-instructions.md) points to. Work that waits on your review is in Section 0, with what was checked; once it is committed it is a line here. The scripts a line names up to `011` were made into one on 2026-12-26, `sql\001-initial.sql`, and are in the repository's history.

- 2026-12-26 - Ctrl+Click on an item's title copies the item with its notes, in a list and on a card (0.3.1.0).
- 2026-12-26 - After step 10: the ten leftovers its look found, mended, and a sidebar that only counts again when an item is added (0.3.0.1).
- 2026-12-26 - M3 step 10, the instruction file cut down to the conventions and where to look, and a look at the whole; M3 is finished with it (0.3.0.0).
- 2026-12-26 - A refresh button on the cards page, and an add box that previews the item it will add (0.2.14.0).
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
- All four densities of rows stay, to be tried longer (2026-12-18).
- The cards page alone has a refresh button; a list has none, the cards being where it is used (2026-12-26).