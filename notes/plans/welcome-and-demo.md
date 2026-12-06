# The welcome page and the demo

A plan, written 2026-12-06 and not built. Two things a visitor meets before signing in: a page at the address of the site itself, and a way to try Mortar without an account. It stands on the decisions in [foundation.md](foundation.md) and on M1 as built ([m1-items.md](m1-items.md)); the queue is [../now.md](../now.md). Nothing here starts until Q16 to Q21 below are answered.

## Goal

Somebody who opens Mortar's domain sees what Mortar is, with the season's artwork, and two ways in: "Sign in with Google" and "Try the demo". The demo is the real app, signed in as a user made for that visitor and filled with projects, views, labels and items, which is removed a day later.

## Out of scope

A marketing site of several pages, screenshots or a video, pricing, a sign-up form, a demo that several visitors share, a demo of sharing or of GitHub sync (neither exists yet), hosting.

## The welcome page

Today `/` is the inbox and requires a signed-in user, so a visitor to the domain is sent to `/sign-in?returnUrl=%2F`. The plan:

| Address | Visitor not signed in | Signed-in user |
|---|---|---|
| `/` | The welcome page | Redirected to `/inbox` |
| `/inbox` | Sent to `/sign-in` with a return address, as any page | The inbox (today's `Home.razor`, renamed `Inbox.razor`) |
| `/sign-in` | The small sign-in card, as now: where a deep link lands, and where an error is shown | Redirected to `/inbox` |

- `Pages/Welcome.razor` at `/`: static (`[ExcludeFromInteractiveRouting]`), `[AllowAnonymous]`, on `SignInLayout`, which already has the backdrop, the theme switch and the footer. A signed-in user is redirected from `OnInitialized`, which on a static page is a plain 302.
- Content, short: the name, one line of what Mortar is, three points with an icon each (an item lives once and can be in several projects; a list and a wall of cards over the same items; labels and views), then the buttons. "Sign in with Google" is the solid one, "Try the demo" the outline one, the development sign-in stays in Development. A link to the repository on GitHub in the footer line or under the buttons.
- The buttons leave the page for good, so they carry `data-enhance-nav="false"`, as the sign-in page's do.
- The head gets a description and Open Graph tags (title, description, an image later), since this is the page a shared link shows.
- What changes with the move: the links to the inbox (`href=""` in `MainLayout`, `NavMenu`, `Cards`, `NotFound`, `ProjectItems`, and one `NavigateTo("")`) become `inbox`; `LocalUrlOrHome` falls back to `/inbox`; `/auth/sign-out` goes to `/`.
- The card on the backdrop is narrow today (`sign-in-card`); the welcome page needs a wider one, as a parameter of the layout or a class of the page.

## The demo

### Why not in memory

Every service reads and writes through `MortarDbContext`. A demo held in memory would need a second implementation of `ItemService`, `ProjectService`, `LabelService`, `ViewService` and `UserSettingsService`, kept in step with the first for ever, or EF Core's in-memory provider, which does not behave like SQL Server (collation, split queries, JSON columns). A demo that cannot be edited would also need a read-only switch through every service and every button.

### What is planned instead

"Try the demo" creates a real user for that visitor, with its own rows, and signs the visitor in as it. Everything then works as it does for anybody: adding, ticking, dragging, labels, views, the colours. Nobody sees another visitor's changes, and there is no read-only mode to build or to keep.

- **Which users are demo users.** One with a login whose provider is `demo` and whose key is a new GUID. No new column and no script: `UserLogins` already holds a provider and a key, and `Users.CreatedAt` gives the age. The display name is "Demo visitor" and the email address a fixed one under `.invalid`.
- **`DemoService`** in `Mortar.Services`:
    - `CreateAsync` builds the user, the login, the inbox, the projects, labels, views and items as one graph and saves once, the way `UserService.SignInAsync` creates a first user.
    - `DeleteAsync(userId)` and `DeleteExpiredAsync(lifetime)` remove demo users only. `Projects`, `Items` and `Views` do not cascade from `Users`, so the service deletes the items, the views and the projects first, then the user, in one transaction.
    - `CountAsync` for the cap below.
- **The content** is code, in `DemoContent.cs` beside the service: about six projects with colours (House, Work, Garden, a holiday, Reading, a side project), three views (Home, Work, This week), each project's labels with a few extra, and 50 to 70 items. Some are done, some starred, a few archived, several in two projects, several labelled, with creation times spread over the last weeks from the moment the demo is made, so the lists look lived in. The inbox has a handful, so there is something to sort.
- **The endpoint** is `POST /auth/demo` with an antiforgery token, as sign-out is: a link that a crawler or a browser's preloading follows must not create users. The button is a small form. It signs in with a cookie that lasts as long as the demo and is not persistent.
- **In the app** a demo user gets one line above the page: this is a demo, it is removed in 24 hours, sign in with Google to keep your own. `MortarPrincipal` carries a claim for it, so the shell needs no query. Signing out of a demo deletes it at once.
- **Clean-up.** A `BackgroundService` in `Mortar.Web` calls `DeleteExpiredAsync` once an hour. `RejectUnknownUserAsync` already signs out a cookie whose user is gone, so a visitor whose demo was removed lands on the welcome page.
- **Abuse.** ASP.NET Core's own rate limiter on the endpoint, a fixed window per address (five demos an hour, say), and a cap on the demo users alive at once; past the cap the welcome page says the demo is busy. Both numbers, the lifetime and an on-off switch are a `Demo` section of configuration (`DemoOptions`), and with the switch off the button is not shown and the endpoint is not mapped.
- **Later milestones.** When sharing (M3) and GitHub sync (M4) arrive, a demo user must not invite anybody or connect an account; each of those plans takes a line for it.

## Steps

Each is a change you can review and commit by itself.

1. ⬜ **The welcome page.** `Welcome.razor` at `/`, the inbox to `/inbox`, the links and redirects that follow, the head tags. No demo button yet.
2. ⬜ **`DemoService` and its content.** Create, delete, delete expired, count; tests for each: the content is there and belongs to the new user, an expired demo goes with all its rows, a young demo and a real user stay.
3. ⬜ **The way in.** `DemoOptions`, `POST /auth/demo` with the rate limiter and the cap, the button on the welcome page, the claim and the line in the shell, sign-out deleting the demo.
4. ⬜ **Clean-up.** The hourly background service.
5. ⬜ **Notes.** `copilot-instructions.md`, the README's feature list, `now.md`.

## Open questions

- **Q16.** The inbox moves to `/inbox` and `/` becomes the welcome page. Agreed, or should the welcome page live elsewhere and `/` stay the inbox?
- **Q17.** Does `/sign-in` stay as the small card for deep links and errors (planned), or does the welcome page take that over too?
- **Q18.** The words of the welcome page: I draft them and you edit, or do you have a line in mind?
- **Q19.** A demo lives 24 hours and is deleted on sign-out. Another lifetime?
- **Q20.** Each visitor edits their own copy freely (planned), where you first thought of a demo that cannot be edited. Agreed?
- **Q21.** The themes of the demo's projects: the household and work mix above, or something closer to how you use Mortar?

## Risks

- Demo rows in the one database: 200 demos of 70 items are 14,000 item rows at the cap, small, but the cap and the clean-up must both work before the site is public.
- The demo content is code that follows the model: a new required column breaks it at compile time or in its tests, which is the reason it has tests.
- An hourly clean-up does not run while the app sleeps on a host that stops idle sites; the next start catches up, since it deletes by age.