# The welcome page and the demo

Two things a visitor meets before signing in: a page at the address of the site itself, and a way to look round Mortar without an account. Planned 2026-12-06 and built in five steps by 2026-12-07. What it built is described in [the instruction file](../../.github/copilot-instructions.md) and each step has its dated line in [../now.md](../now.md); this page keeps what stayed open and the answers the work stands on. The decisions are in [foundation.md](foundation.md).

## What it gives

Somebody who opens Mortar's address sees what Mortar is, with the season's artwork, and the ways in: "Sign in with Google" and, while `Demo:Enabled` is true, "Demo (read only)". The demo is the real app, signed in as the one demo user that every visitor shares, filled with seven projects, three views and 86 items. A visitor can open everything and change nothing: the controls that create are disabled, every other control stays and the services refuse the change, with a message that says so. The demo is built as the app starts and replaced when its content changes or after `Demo:RebuildAfterDays`.

Out of scope, then and now: a marketing site of several pages, screenshots or a video, pricing, a sign-up form, a demo a visitor can edit, a demo user per visitor.

## Welcome and About wording

On 2026-12-18 the maintainer chose the wording in Q23 and the new About introduction. The public pages use “to-do list” and “task”. The signed-in app keeps “item”. About mentions Microsoft To Do, Todoist and Gmail and illustrates one task in two projects with the demo's white paint.

Version 0.1.19.2 is reviewed and committed. The solution built without warnings in a separate output directory and all 250 tests passed. Checked both pages at desktop and phone widths in light and dark modes. Verified the title, description and Open Graph fields on `/` and `/sign-in`. In the read-only demo, “White paint, five litres” appeared in Shopping and Home DIY, “New item” was disabled and the search box still said “Search items”.

## Open

Not built, each small:

- An image for the welcome page's Open Graph tags; a shared link shows the title and the description only.
- The demo is off outside Development. Switching it on where Mortar is hosted is one setting, `Demo:Enabled`, and belongs to hosting, which is the maintainer's.
- The plan of M4 (GitHub) takes a line: a connected account is refused for a read-only user like every other change, and its methods get a call in `ReadOnlyUserTests`, as the invitations of M6 have.
- The demo shows nothing of sharing, which M6 built, nor of sync, which is not built; `DemoContent` grows with them.
- A base component that carries `IsReadOnly` was considered on 2026-12-07 and left: nine components declare the cascading parameter themselves. The time for it is a second thing most components need, or M6, sharing, which may make "may this user change this" a question per project.

Not checked in a browser by the assistant:

- Firefox and Safari; everything was walked in Chromium. The welcome page's heading is centred by its capitals with `text-box-trim`, which Firefox does not have yet, so it sits a little lower there.
- A drag, a rename and a delete as the demo's visitor. They go through the same guard as the changes that were tried, and `ReadOnlyUserTests` covers each.
- A screen reader: whether the refused change's message, a `role="status"`, is read out.
- A visitor who is in the demo while it is rebuilt: `RejectUnknownUserAsync` signs out a cookie whose user is gone, which should land on the welcome page.
- Two instances starting at once: the login's key lets one build the demo, and the other logs a failure.

## Settled questions

Q16 to Q21 were answered by the maintainer on 2026-12-06. Q22 to Q25 each had a planned answer, which was built; the maintainer reviewed and committed the result on 2026-12-07 without asking for another.

| # | Question | Answer |
|---|---|---|
| Q16 | Where the inbox goes | `/inbox`; `/` is the welcome page |
| Q17 | The welcome page and `/sign-in` | One light page: the theme switch at the top, the card, and two buttons, "Sign in with Google" and the demo, with the development sign-in in Development |
| Q18 | The page's words | A short text above the card, proposed by the assistant |
| Q19 | A demo's lifetime | Not needed: one demo user for everybody, in place of a user per visitor |
| Q20 | A demo each visitor edits | No: read only. Changing colours in the demo was considered and dropped. Controls that create are disabled where that is possible, and the button reads "Demo (read only)" |
| Q21 | The demo's projects | Household, dev work and travel with friends, and more of them so the demo looks busy: Shopping, Home DIY, The cabin |
| Q22 | Controls that change something | They stay enabled in the demo and show "This is a demo: changes are not saved." when pressed; disabling them too would grey the demo out |
| Q23 | The two lines above the card, revised 2026-12-18 | "One to-do list for home, work and everything in between." and "A task can belong to several projects. Add it once, find it wherever you need it." |
| Q24 | Where the demo is on | In Development by default, off elsewhere until it is switched on |
| Q25 | The demo's size | Seven projects beside the inbox and 86 items |