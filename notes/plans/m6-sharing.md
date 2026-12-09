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

- 🟡 **Step 1, membership and access** (built 2026-12-09, waits on review; `sql\005-sharing.sql`): `ProjectMembers`, `Items.CreatedById`, `Project.Role` as the signed-in user's role, and every query and change of the services by access and not by owner (`Access`). The pages show a shared project, leave the owner's actions out of its menu for a member, and disable adding and the done tick for a viewer. Nothing invites a member yet. To try it, sign in as a second user once, then, with the two ids from `Users` and the project's from `Projects`:

    ```sql
    INSERT dbo.ProjectMembers (ProjectId, UserId, Role, Position, AddedAt) VALUES (@projectId, @memberId, N'Editor', 0, SYSUTCDATETIME());
    ```

    The role is `Editor` or `Viewer`. Never add a row for an inbox.
- ⬜ **Step 2, invitations and members**: the invitation link, the page that accepts it, the members of a project with their roles, leaving a project. With it, the controls a viewer cannot use are disabled, and a refused change says so.
- ⬜ **Step 3, personal stars and who added an item**: `ItemStars` in place of `Items.IsStarred`; the name of who added an item in its dialog.

## Open

- Until step 3 a star is shared: an editor who stars an item stars it for everybody who sees it, and a viewer cannot star.
- Until step 2 a viewer's change is ignored without a message, as a change to a row that is gone is. Adding and the done tick are disabled for a viewer; the star, the archive button, the label menus, the label box and the item's dialog are not yet.
- A shared item cannot go into a project of the member's own (S8): a drag of one onto such a card, and the list's bar with rows of several owners selected, do nothing for it, without a message.
- Nothing in the code refuses a member of an inbox; step 2, which adds members, must.
- A member's sidebar counts and label names take in the shared projects, so a label name of a shared project appears among the member's own.
- The demo shows nothing of sharing yet.
- A shared item an owner moves to a private project stays visible to members while the shared project still holds it, and not after.