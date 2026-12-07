# The welcome page and the demo

A plan, written 2026-12-06 and rewritten the same day after the maintainer's answers; steps 1 and 2 are built and committed, step 3 is built and waits on review, the rest is not built. Two things a visitor meets before signing in: a page at the address of the site itself, and a way to look round Mortar without an account. It stands on the decisions in [foundation.md](foundation.md) and on M1 as built ([m1-items.md](m1-items.md)); the queue is [../now.md](../now.md). Q16 to Q21 are answered; Q22 to Q25 below are small and each has a planned answer, so the work can start on a "go".

## Goal

Somebody who opens Mortar's domain sees what Mortar is, with the season's artwork, and two ways in: "Sign in with Google" and "Demo (read only)". The demo is the real app, signed in as the one demo user that every visitor shares, filled with projects, views, labels and items. A visitor can open everything and change nothing.

## Out of scope

A marketing site of several pages, screenshots or a video, pricing, a sign-up form, a demo a visitor can edit, a demo user per visitor, a demo of sharing or of GitHub sync (neither exists yet), hosting.

## The welcome page

Built in step 1 and committed. The welcome page is what the sign-in page was, kept light, at both addresses:

| Address | Visitor not signed in | Signed-in user |
|---|---|---|
| `/` | The welcome page | Redirected to `/inbox` |
| `/sign-in` | The same page: where a deep link lands with its return address, and where a sign-in error is shown | Redirected to the return address, or `/inbox` |
| `/inbox` | Sent to `/sign-in` with a return address, as any page | The inbox (`Inbox.razor`) |

- One component with two routes, `Welcome.razor`: static (`[ExcludeFromInteractiveRouting]`), `[AllowAnonymous]`, on `SignInLayout`, which has the backdrop, the theme switch at the top and the footer; the card itself is in the page, so the words can stand above it. A signed-in user is redirected from `OnInitialized`, which on a static page is a plain 302.
- Above the card, two lines: "One inbox for home, work and everything between." as the heading, and under it "An item lives once and can sit in several projects, like an email with several labels." The card keeps the name and its buttons.
- The buttons: "Sign in with Google", solid; "Demo (read only)", outline, shown while `Demo:Enabled` is true; "Sign in as the local developer", in Development only, as now. They leave the page for good, so they carry `data-enhance-nav="false"`.
- The head has a description and Open Graph tags (title, description, address; an image later), since this is the page a shared link shows.
- With the move, the links to the inbox are `href="inbox"`, `LocalUrlOrHome` became `LocalUrlOrInbox`, which takes `/` for the inbox, and `/auth/sign-out` goes to `/`.

## The demo

### One user, read only

Every visitor who presses "Demo (read only)" is signed in as the same user. It is an ordinary user with its own rows, so every page and every query works as it does for anybody, and no service needs a second implementation. What makes it a demo is that nothing it does is stored.

- **Which user is the demo user.** The one whose login has the provider `demo`. No new column and no script: `UserLogins` already holds a provider and a key. The key is the content's version (below). The display name is "Demo visitor" and the email address a fixed one under `.invalid`.
- **The way in** is `GET /auth/demo`, mapped only while `Demo:Enabled` is true: it signs in with a cookie that is not persistent and goes to `/inbox`. It creates nothing, so a crawler or a browser's preloading that follows the link does no harm. `MortarPrincipal` gives the cookie a claim that says read only, so neither the shell nor a service needs a query to know.

### Refusing changes, in the services

Built in step 2. Hiding buttons is not enough: the server refuses.

- `CurrentUser` has `IsReadOnlyAsync()`, `GetIdForWritingAsync()` and `GetIdForCreatingAsync()`. A service method that changes something starts with `if (await currentUser.GetIdForWritingAsync() is not { } userId) return;`: a read-only user gets no id, `ChangeRefused` is raised for the shell, and the method has done nothing. A method that returns what it made (`CaptureAsync`, `CreateAsync`) asks `GetIdForCreatingAsync()`, which throws `InvalidOperationException` for a read-only user: its buttons are the disabled ones, so only a forged request gets there.
- `ReadOnlyUserTests` calls every public method of the five services that is not a query, for a read-only user: no row is different afterwards. The same call for an ordinary user must change something, and a method with no call there fails a test that finds the methods by reflection, so a new changing method cannot forget the guard unnoticed.
- The same guard later stops a demo user from inviting anybody (M3) or connecting an account (M4); each of those plans takes a line for it.

### What a demo visitor sees

- **A line above every page** (`DemoBar`): "This is a read-only demo: look round, nothing you change is saved." with the button "Leave the demo to sign in", which signs the demo's user out and lands on the welcome page.
- **Controls that create are disabled**, with a title that says why: the "Add an item" box of a list, the add button of a card, "New item", "New project" and "New view" in the sidebar, "New view" on the cards page, the "New label" box. The shell cascades one `IsReadOnly` value from the claim and these few places read it; nothing is asked of a service.
- **Controls that change stay** (a tick, a star, archive, a drag, a rename, a delete, a colour, the notes of an item, the selection bar): there are many, and a visitor should see what Mortar can do. Pressing one changes nothing: `CurrentUser` raises an event when it refuses, and `DemoRefusal` shows one message for four seconds, "This is a demo: changes are not saved.", in the shell and inside the item's dialog, which covers the shell's. A component that changes a row in place without reloading (the done tick) does not ask the service for a read-only user: it draws the box again, by a key that counts the refused ticks, so the tick does not stay ticked.
- **Light and dark** work as for anybody, since the choice is kept in the browser. The main colour and the colours of projects and labels are stored on the user, and they are refused like every other change.

### The content

Built in step 3. Code, in `DemoContent.cs` beside the service, so it follows the model and breaks at compile time when the model changes.

- **Projects**, seven with a colour each: Household, Shopping, Home DIY, The cabin, Website relaunch (the dev work), Lisbon with friends (the travel), Reading. The inbox has a handful of unsorted items, so the inbox rule shows.
- **Views**: Home (Household, Shopping, Home DIY, The cabin), Work (Website relaunch), This week (a mix).
- **Labels**: each project's default four, with a few of its own (Shopping: `groceries`, `hardware`; Website relaunch: `bug`, `design`; Lisbon with friends: `booked`), in different colours.
- **Items**, 86: some done, some starred, a few archived, several in two projects (paint is in Home DIY and Shopping; a cabin weekend is in The cabin and Lisbon with friends), several labelled, a few with Markdown notes that show a list, a link and a table. Creation times are spread over the weeks before the demo is built.

### Building and rebuilding it

- **`DemoService`** in `Mortar.Services`: `EnsureAsync` builds the user, the login, the inbox, the projects, labels, views and items as one graph and saves once, the way `UserService.SignInAsync` creates a first user; `GetUserAsync` gives the endpoint the user to sign in.
- **When.** As the app starts while `Demo:Enabled` is true, by `DemoBuilder`, a background service: beside the start and not before it, so a database that is away does not hold the start up, and a failure is logged and leaves the app without a demo until the next start. The demo is rebuilt when the login's key is not `DemoContent.Version`, so a changed content replaces the old one, or when the user is older than `Demo:RebuildAfterDays` (30), so the dates do not grow stale. A rebuild deletes the old demo user first: `Projects`, `Items` and `Views` do not cascade from `Users`, so the items, the views and the projects go first, then the user, in one transaction. `RejectUnknownUserAsync` already signs out a cookie whose user is gone, so a visitor in a demo that was rebuilt lands on the welcome page.
- **Configuration.** A `Demo` section (`DemoOptions`): `Enabled` and `RebuildAfterDays`. With `Enabled` false the button is not shown, the endpoint is not mapped and nothing is built.

## Steps

Each is a change you can review and commit by itself.

1. ✅ **The welcome page.** Built 2026-12-06. `Welcome.razor` at `/` and `/sign-in`, the two lines above the card, the inbox to `/inbox`, the links and redirects that follow, the head tags. No demo button yet.
2. ✅ **Read only.** Built 2026-12-06. The claim, `CurrentUser.IsReadOnlyAsync` and `GetIdForWritingAsync`, the guard in every changing method, the tests. Nothing uses it yet.
3. ✅ **The demo's content.** Built 2026-12-07. `DemoOptions`, `DemoContent`, `DemoService` with the build at start-up and the rebuild, and their tests.
4. 🟡 **The way in and the shell.** Built 2026-12-07, waiting on review. `GET /auth/demo` and the button on the welcome page, both only while `Demo:Enabled` is true; `DemoBar`, the line above the page; `ReadOnlyUser` and the cascaded `IsReadOnly`, which disables the controls that create; `DemoRefusal`, the message when a change is refused. "New item" in the sidebar is disabled for everybody until it does something.
5. ⬜ **Notes.** `copilot-instructions.md`, the README's feature list, `now.md`.

## Settled questions

Answered by the maintainer on 2026-12-06.

| # | Question | Answer |
|---|---|---|
| Q16 | Where the inbox goes | `/inbox`; `/` is the welcome page |
| Q17 | The welcome page and `/sign-in` | One light page: the theme switch at the top, the card, and two buttons, "Sign in with Google" and the demo, with the development sign-in in Development |
| Q18 | The page's words | A short text above the card, proposed by the assistant: the two lines above |
| Q19 | A demo's lifetime | Not needed: one demo user for everybody, in place of a user per visitor |
| Q20 | A demo each visitor edits | No: read only. Changing colours in the demo was considered and dropped. Controls that create are disabled where that is possible, and the button reads "Demo (read only)" |
| Q21 | The demo's projects | Household, dev work and travel with friends, and more of them so the demo looks busy: Shopping, Home DIY, The cabin |

## Open questions

Each has a planned answer; say only where you want another.

- **Q22.** Controls that change something (tick, star, archive, drag, rename, delete, colours) stay enabled in the demo and show the "changes are not saved" message when pressed (planned). The other way is to disable those too, which is a pass through every component and makes the demo look greyed out.
- **Q23.** The two lines above the card as written above, or other words?
- **Q24.** Is the demo on in Development by default (planned: yes, so it is seen while working), and off in production until you switch it on?
- **Q25.** Seven projects and about 80 items (planned). More, or other names?

## Risks

- A changing method without the guard lets a visitor write to the one demo everybody sees. The tests in step 2 are what stands against it, and the monthly rebuild is what repairs it.
- The demo content is code that follows the model: a new required column breaks it at compile time or in its tests, which is the reason it has tests.
- The build adds a query to every start, and a rebuild a few hundred inserts once a month. It runs beside the start; when it fails it logs and gives up, and the demo button then finds no demo user and must say so (step 4).