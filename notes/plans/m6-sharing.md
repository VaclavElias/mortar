# M6, sharing

How a project is shared with other users. Agreed with the maintainer on 2026-12-09, who took the proposal as it stood; built in three steps and taken as done on 2026-12-09. What is under Open stays open. The roadmap is [../now.md](../now.md).

## Decisions

| | Decision | Why |
|---|---|---|
| S1 | Three roles per project: **Owner**, **Editor**, **Viewer** | The pattern of Azure (Owner, Contributor, Reader) and Google Drive (Owner, Editor, Viewer) |
| S2 | One owner per project, `Projects.OwnerId` as before; members are rows of `ProjectMembers` with the role Editor or Viewer | The owner is never a member row, so a project cannot lose its owner |
| S3 | The owner renames, colours and deletes the project and, from step 2, manages its members | An Admin role waits until somebody other than the owner must manage members |
| S4 | An editor adds, edits, ticks, archives and labels any item of the project and edits the project's labels | In a task list somebody else must be able to tick or fix an item |
| S5 | No "own items only" role. `Items.CreatedById` records who added an item from the start | The role can be added later without touching the data |
| S6 | A viewer reads | |
| S7 | The inbox is never shared | It is where a user's loose items are |
| S8 | An item belongs to one owner's projects only: `Items.OwnerId` is the owner of every project that holds it | A member cannot put a shared item into a project of their own, so an item never straddles two people's projects |
| S9 | A member sees a shared item with the projects and labels they have access to, and nothing of the owner's other projects | The owner's private projects stay private |
| S10 | An item taken out of its last project goes to its owner's inbox, whoever took it out; a member then no longer sees it | The inbox rule stays in one place and an item is never lost |
| S11 | Invitation by a link the owner copies: it carries a role, works once, expires after a week and can be revoked | There is no email yet, and Mortar does not trust a provider's email address; email later only delivers the same link |
| S12 | Done and archived are shared; a star becomes personal (step 3) | A star is a person's own mark |
| S13 | Views, settings and the order of the cards are personal: a member's place for a shared project is `ProjectMembers.Position` | Each person arranges their own page |
| S14 | Sharing is by project and never by item: everything in a shared project is shared, an item added to it at once, whoever adds it | Asked by the maintainer on 2026-12-09. What must stay private goes in a project that is not shared |

## Steps

- ✅ **Step 1, membership and access** (2026-12-09, `sql\005-sharing.sql`): `ProjectMembers`, `Items.CreatedById`, `Project.Role` as the signed-in user's role, and every query and change of the services by access and not by owner (`Access`).
- ✅ **Step 2, invitations and members** (2026-12-09, `sql\006-invitations.sql`): `ProjectInvitations` and `SharingService`; the members page, the page that accepts a link, and a viewer's controls disabled or left out.
- ✅ **Step 3, personal stars and who added an item** (2026-12-09, `sql\007-item-stars.sql`): `ItemStars`, a row for each user's star, in place of `Items.IsStarred`, which the script drops after giving each star that exists to its item's owner. Whoever sees an item stars it, a viewer too; nobody sees another's star, the Starred page and its count are each user's own, and a star does not count as a change to the item. A member who leaves or is taken out loses the stars on what they do not see any more. The item's dialog says who added it where that can be somebody else: on an item a member added, and on every item of a project shared with the user.

## Open

- A star on an item that leaves a shared project, while the member stays in the project, is kept and not seen; it shows again if the item comes back. Only leaving the project removes it.
- Who added an item is said in its dialog only, not in a list or on a card.
- The sidebar's Starred count does not follow a star as it is set: it is counted when the sidebar loads again, as before this step.
- A change the service does not allow is still ignored without a message, as a change to a row that is gone is; step 2 disables a viewer's controls and adds no message. Where it can still happen: the list's bar with a viewer's rows selected, a label dragged from the sidebar onto a viewer's item, and a page left open while the owner changes the role.
- A member's page does not hear of a role change or of being taken out until it is loaded again: `ProjectService.Changed` reaches the circuit that made the change only.
- A link is shown once. An owner who loses it takes the invitation back and makes another; the list of pending links cannot say which is which beyond the role and the date.
- Anybody who has the link and an account can accept it: there is no check of who that is, by decision (no email).
- A shared item cannot go into a project of the member's own (S8): a drag of one onto such a card, and the list's bar with rows of several owners selected, do nothing for it, without a message.
- A member's sidebar counts and label names take in the shared projects, so a label name of a shared project appears among the member's own.
- The demo shows nothing of sharing yet.
- A shared item an owner moves to a private project stays visible to members while the shared project still holds it, and not after.