# Now

The one page to open first: what waits on you, the roadmap, and what is done. What is decided and cannot be read from the code is in [decisions.md](decisions.md). Updated 2026-12-26.

Mortar runs on an Azure web app. You can sign in with Google or Microsoft, add items, open one to write its notes, mark them done, star, archive and delete them, several at once, sort them into projects, label them, search them, arrange the project cards as you like and share a project; a visitor can look round a read-only demo.

> **Reprioritised by Vaclav:** (nothing yet - write a line here when you reorder, and I follow it)

⬜ not started · 🟡 in progress · ⏸ waiting on a decision or on someone else · ✅ done · 💡 idea

## 0. Waiting on you

What I cannot move until you act, newest last. I keep the list current and drop a line as soon as it is answered.

- ⏸ **An add box that loses nothing, and a long title shown in full: for your review** (0.3.1.2, no script).
    - The add box. `wwwroot/boxes.js` empties the box in the browser as its form is sent, and the server no longer does: its answer came a trip later and took with it what was typed meanwhile. A list's box and a card's.
    - The title. In the item's dialog the title is text, all of it, on as many lines as it takes. A click makes it the box, with the caret where the click was, and it stays the box until the dialog closes (`TitleBox`). Tab reaches the text, and Enter or the space bar makes it the box too. The title of an item you may only look at stays text. On a narrow screen the close button stands at the top beside a long title.
    - Checked: a build with no warnings, 481 tests, NDepend with the accepted issue alone, and the format of every changed file. In a browser, on a build and a database of the session's own, dropped afterwards:
        - Titles typed key by key with no pause after Enter, in a list and on a card: every item whole, where the build before this change, given the same keys, ran three titles into one and lost a letter. A title typed while a store was held up for ten seconds stayed in the box. Enter three times adds one item.
        - A title of two lines: the border under the pointer; a click in the first and in the second line, the caret where the click was and in sight; what was typed there stored by Ctrl+Enter; the text at the same place before and after; the text reached with Tab and made the box with the space bar; seven lines at 375 wide, in dark; and as a viewer of a shared project, where a click leaves it text.
    - Not checked: a touch screen, so whether a phone brings its keyboard at the first tap; Firefox and Safari; a screen reader.
    - J and K are as they were, J to the next row and K to the previous, as in Gmail: yours to say whether to turn them round.

## 1. Roadmap

What is in hand first, then what is next, in the order I think it should go.

- 🟡 **Now: using the app and refining it** - you test Mortar and ask for what makes it friendlier to use, a piece at a time; M4 and M5 wait for that (your word, 2026-12-26).
- ⬜ **M4, GitHub Issues** - a project is linked by its owner and needs nothing of sharing. What is agreed for it → [decisions.md](decisions.md#for-m4-and-m5-external-sources). It starts with a plan.
    - ⬜ Connect a GitHub account; link a project to a repository.
    - ⬜ Import, then push local changes, then webhooks in place of polling.
- ⬜ **M5, Azure DevOps** - the same shape as M4 behind the same abstraction.
- 💡 **M7, later** - what has no date yet, in no order:
    - Saved searches, decided in detail → [decisions.md](decisions.md#for-m7-later).
    - Live pages for others: telling somebody else who sees a shared project of a change, and a second instance of the app → [decisions.md](decisions.md#for-m7-later).
    - Snooze and due dates with a reminder.
    - A third sign-in provider (GitHub), and linking a second login to a signed-in user, so one person with Google and Microsoft is one user.
    - A second database provider (PostgreSQL), for a cheap self-hosted setup.
    - Full-text search in place of the simple one.
    - Personal labels that follow an item across projects, if the inbox's own labels are not enough.

## 2. Done

Newest first, a line each. What a piece of work did is in its commit. Work that waits on your review is in Section 0, with what was checked; once it is committed it is a line here.

- 2026-12-26 - The schema as one script, `sql\001-initial.sql`, in place of eleven (0.3.1.1). You ran the statement that left the hosted database's `SchemaVersions` with its first row.
- 2026-12-26 - Ctrl+Click on an item's title copies the item with its notes (0.3.1.0).
- 2026-12-26 - M3, cards that stay where you put them and refactoring round 3 (0.2.3.0 to 0.3.0.1).
- 2026-12-25 - M2, everyday use: search with its filters, "New item", the hint of notes, the sidebar's counts, the keys of a list (0.2.0.0 to 0.2.2.2).
- 2026-12-18 - Bootstrap compiled from its Sass, thirteen colours and the theme page; the About and the account page; the density of rows; export and import; the seasons (0.1.14.0 to 0.1.19.3).
- 2026-12-09 - M6, sharing, brought forward by you; sign-in with a personal Microsoft account (0.1.8.0 to 0.1.13.0).
- 2026-12-07 - The welcome page and the demo; the deployment to Azure by a workflow run by hand.
- 2026-12-06 - M1, items for one user.
- 2026-12-04 - M0, the ground: the shell on Bootstrap 6 and the conventions.