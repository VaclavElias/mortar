# Decisions

What is decided and cannot be read from the code: what is agreed for work that is not built, why a few things are as they are, what was decided against, and what nobody has checked. How a built part works is said beside its code, which the [instruction file](../.github/copilot-instructions.md#where-to-look) points to, and the story of a piece of work is in its commits. The queue is [now.md](now.md).

## For M4 and M5, external sources

Agreed and not built. M4 is GitHub Issues; M5 is Azure DevOps, the second implementation of the same abstraction and not a second design. A part of M5 is brought forward as a trial, with subtasks: `plans/subtasks-and-azure-devops.md` (2027-01-01).

- **Signing in and access are apart.** Connecting GitHub or Azure DevOps is a flow of its own, and its token is stored encrypted with Data Protection: signing in with Google says nothing about a repository. The GitHub connection is a GitHub App, installed on chosen repositories, which delivers webhooks.
- **One home.** An item has at most one external link, since an issue lives in one repository; its other projects are local. Mortar's notes stay apart from the issue's description and are seen by the members who see the item.
- **The order:** import, then push, then webhooks in place of polling. Conflicts are settled per field, and the last writer wins. An import run twice makes nothing twice.
- **Fields.** Which changes of the title and of done travel, and in which direction, is for M4's plan. Stars, layouts and Mortar's notes never go out. GitHub's labels come into Mortar one way, for the labels the user chooses.
- **Authority.** An editor of a shared project can change an item that is also in a private project linked to a repository. An edit goes out only with authority through the linked project, a background job keeps to that too, and the private project and what it is linked to stay hidden from that editor.
- **Lifecycle.** Deleting here, ignoring what comes later, disconnecting, and closing there are four things. The plan settles what a later import does with an item that was deleted here.
- **The caller.** A background job makes a scope of its own and tells `CurrentUser` whom it works for; a job for one connection is limited to its linked project. Connecting an account is refused for a read-only user, like every other change.
- **Tables to come:** an external link on an item (provider, external id, address, when it changed there, when it was last synced) and a source on a project (provider, repository or organisation and project, connection).

## For M7, later

- **Saved searches.** Decided and not built, since nobody has needed one. A saved search is a name and the text of the search box, kept from the search page and listed in a section of its own in the sidebar. One that is started from a project's page keeps that project by its id: it stays in that project through a rename, says that it is not available when the project is deleted or access is lost, and searches everywhere only once the user takes the project off. The id travels apart from the words, in the address too (`/search?projectId=42&q=login`); `project:website` typed by hand stays a search by name, and two projects can be called Website. It adds a table, `SavedSearches`, which `ReadOnlyUserTests` and `UserData` take in. A card view stays what it is, a set of projects.
- **Live pages for others.** A page takes a change it is told of, and `ChangeRelay` tells the user's own other windows, through the app's memory. Telling somebody else who sees a shared project, or a window on a second instance of the app, gets a plan of its own when sharing is missed live or when M4 reaches webhooks. It has to settle who is told (each change finds the project's members, or the pages are told which project changed and decide themselves), a message service behind `ChangeRelay` for a second instance, and a change made outside a circuit, which nobody passes on today.

## Why it is so

Choices that somebody may ask to change. Each was the maintainer's.

- **Roles.** A project has an owner, editors and viewers. The owner is `Projects.OwnerId` and never a row of `ProjectMembers`, so a project cannot lose its owner. An admin role waits until somebody other than the owner must manage members. A role for "own items only" can come without touching the data, since `Items.CreatedById` says who added an item.
- **Sharing is by project, never by item.** Everything in a shared project is shared, and what must stay private goes in a project that is not. The inbox is never shared.
- **An item is in one owner's projects only,** so a member cannot put a shared item into a project of their own. An item taken out of its last project goes to its owner's inbox, whoever took it out.
- **An invitation is a link the owner copies.** There is no email, and Mortar does not trust a provider's email address. Anybody with the link and an account can accept it, once, within a week.
- **What is shared and what is personal.** Done and archived are shared. Stars, views, settings and where the cards stand are each user's own.
- **Words.** The welcome and the About page say "to-do list" and "task"; the signed-in app says "item" (2026-12-18).

Left as it is, each by the maintainer's word:

- On a narrow screen the page behind a dialog can scroll.
- Firefox has neither the cross in the search box nor the event that ends a search with it.
- The four card layouts and the four densities of rows all stay, to be tried longer.
- The import always adds and matches nothing with what is there; a label it makes gets the default colour.
- Escape stores what is typed in an item's dialog, as every other way of closing it does.
- The footer keeps the "v" before the version.
- J goes to the next row and K to the previous, as in Gmail, and not the other way round, as the arrows to the left and to the right would have it.
- The cards page alone has a refresh button; a list has none.

## Decided against

So that it is not proposed again without a new reason.

- **The owner as a row of `ProjectMembers`.** `Projects.OwnerId` must stay, since items follow it, so the owner would be stored twice, and a missing row would hide a project from its owner.
- **One filter behind every list.** A project's page finds its items by the project's id and the search by its name, and two projects can have one name.
- **Projects, labels and views loaded once for a circuit.** Nothing measured says the loading is slow, and a cache that is out of date is a worse fault than a few small queries.
- **One class for everything that is dragged.** A card or an item dragged on the cards page lives as long as the page, a label dragged from the sidebar as long as the circuit.
- **"The owner or a member" written once in `Access`.** It is two questions in most rules. Worth another look only if EF Core translates one shared expression inside the rules for items and labels.
- **A base component that carries `IsReadOnly`.** The components that need it declare the cascading parameter themselves.
- **An order of one's own for the items in a project.** Not asked for; it is one column in `ItemProjects` if it is.
- **Moving a card by touch.** The browser's own drag does not work there, and the menu does.
- **The masonry card wall, and saved views as "a filter with a layout".** The columns are made in code (`CardGrid`), and a view is a set of projects.
- **For the welcome page:** a site of several pages, screenshots or a video, pricing, a sign-up form, a demo a visitor can edit, a demo user for each visitor.

## Known gaps

Small, not built, and none asked for.

- A change the service does not allow is ignored without a message where no control could know of it: a label dragged onto a viewer's item, a shared item dragged onto a card of the member's own, a page left open while the owner changes the role.
- A member's page does not hear of a change of role, or of being taken out, until it is loaded again.
- A member's sidebar shows the label names of the shared projects among the member's own.
- An invitation's link is shown once, and the list of pending links tells them apart by role and date alone.
- The demo shows nothing of sharing. It is on in Development alone; `Demo:Enabled` switches it on where Mortar is hosted.
- Enter pressed in an add box before the server has heard the title's first letter does nothing, the "Add" button being disabled until then; the letter stays in the box. A tool that types with no pause meets it, a person does not.
- The export names a subtask's item by its title, and the import puts a subtask under the nearest row above it with that title: a file whose rows were sorted anew can put one under another item of the same title.
- A card item's plus for a first subtask shows on the pointer or the focus; a touch screen adds the first in the item's dialog. Firefox starts no drag of a list's row from its title, which is a button.
- Notes can be stored on a subtask by a dialog that was open on it as an item when somebody else made it a subtask; nothing shows them.
- A subtask's menu offers the other items shown beside its own; in a list that mixes owners, one of another owner's that shares no project with it is left out, and a move the menu asked for and the service refuses says nothing; a row dropped on another row is told why.
- The row a dragged subtask is over is not lit, and a list does not hold back a change from elsewhere while a subtask is dragged.
- A database that does not read by snapshot can choose a list's read as the victim of a deadlock (error 1205) when it meets a change that writes an item's row and then its places in one transaction, as a move of a subtask and a change of places do. Seen once, on 2027-01-01, on a LocalDB database. Azure SQL reads by snapshot from the start, the tests' database is set so by `DatabaseFixture`, and the development database is set so by hand (`READ_COMMITTED_SNAPSHOT ON`); a database made new for development needs it again.
- Several items added to a project from a list's bar while that project is deleted: both read the project's row with a lock, and it was never seen whether SQL Server ends one of them as the victim of a deadlock.

Never checked by a session; the maintainer tests each piece in the browser:

- Firefox and Safari. The welcome page's heading sits a little lower in Firefox, which has no `text-box-trim`.
- A touch screen, a drag with a real pointer, a screen reader, and a real device that asks for less motion.
- A second real account as a member of a shared project; the tests carry the rules.
- Two instances of the app, also for the demo that each would build as it starts.
- A slow connection, where the cards page waits longest for the window's width, and a very long note in the dialog.