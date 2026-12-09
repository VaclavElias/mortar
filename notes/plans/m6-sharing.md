# M6, sharing

How a project is shared with other users. Agreed with the maintainer on 2026-12-09, who took the proposal as it stood; built in steps, each left for review. The roadmap is [../now.md](../now.md).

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
- 🟡 **Step 2, invitations and members** (built 2026-12-09, waits on review; `sql\006-invitations.sql`): `ProjectInvitations` and `SharingService`. The owner makes a link for an editor or a viewer on the project's members page (`/projects/{id}/members`, "Share" in the project's menu) and sends it by any means; the token is 32 random bytes, shown once, and only its SHA-256 hash is stored. The link (`/invitations/{token}`) says who shares what and as what, and nothing happens until the visitor presses Accept, so a chat's preview of the link does not use it up. It works once and for a week, and the owner takes it back; an invitation that is used or taken back is deleted. Somebody already in the project uses nothing up. The owner changes a member's role and takes a member out; a member sees who is in the project and leaves it, and either way the project goes out of that member's views. What a viewer cannot use is disabled or left out: the star, the archive button, the label and project menus of a row, the label box, the drag of a label or of a card's item, and the item's dialog, which a viewer reads.
- ⬜ **Step 3, personal stars and who added an item**: `ItemStars` in place of `Items.IsStarred`; the name of who added an item in its dialog.

## Open

- Until step 3 a star is shared: an editor who stars an item stars it for everybody who sees it, and a viewer cannot star.
- A change the service does not allow is still ignored without a message, as a change to a row that is gone is; step 2 disables a viewer's controls and adds no message. Where it can still happen: the list's bar with a viewer's rows selected, a label dragged from the sidebar onto a viewer's item, and a page left open while the owner changes the role.
- A member's page does not hear of a role change or of being taken out until it is loaded again: `ProjectService.Changed` reaches the circuit that made the change only.
- A link is shown once. An owner who loses it takes the invitation back and makes another; the list of pending links cannot say which is which beyond the role and the date.
- Anybody who has the link and an account can accept it: there is no check of who that is, by decision (no email).
- A shared item cannot go into a project of the member's own (S8): a drag of one onto such a card, and the list's bar with rows of several owners selected, do nothing for it, without a message.
- A member's sidebar counts and label names take in the shared projects, so a label name of a shared project appears among the member's own.
- The demo shows nothing of sharing yet.
- A shared item an owner moves to a private project stays visible to members while the shared project still holds it, and not after.