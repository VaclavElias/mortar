# M3 feedback, one item in many projects

**Draft for review, 2026-12-25.** Read alongside the [current M3 plan](m3-rework.md) and the [roadmap](../now.md). The maintainer agreed the six directions below. The proposed design, order of work and database conversion are still open. No M3 code or scripts have been written.

The [About page](../../src/Mortar.Web/Components/Pages/About.razor) gives us a useful test. Put “Buy white paint” in Shopping and Home DIY. Start typing another item on Home DIY, then tick the paint on Shopping. Both cards should show it done immediately. Neither row should move and the unfinished text should stay put. A member of Shopping alone should see the tick and learn nothing about Home DIY.

## Six decisions from the review

| | Agreed direction | Effect on the current plan |
|---|---|---|
| 1 | Give an item's place in a project its own entity, `ItemProject`, and attach the project's labels through it. | Strengthen the [sharing rules S8 to S10](m6-sharing.md#decisions) in the database. |
| 2 | Introduce read models and split services where the responsibilities differ. | Revisit the decision to keep `ItemService` whole. Apply the inbox rule in one place. |
| 3 | Warn when two people edit the same notes. Keep the user's draft available. | Extend R8 beyond saving the title and notes independently. |
| 4 | Keep Mortar notes separate from an external issue's description. | Define what M4 and M5 may exchange before adding provider tables. |
| 5 | Lay the groundwork for live updates in M3. | Handle individual changes within a page now. Delivery across tabs and users still warrants its own plan. |
| 6 | Keep a practical way to carry the maintainer's data forward. A fresh database is acceptable if it makes the redesign simpler. | There is one current user. For tables that need a redesign, try the [direct SQL transfer](#database-migration-by-sql) first. |

Keep Blazor Interactive Server, Bootstrap 6, the four projects, `IDbContextFactory`, SQL Server, hand-written scripts and LocalDB tests. Keep `Projects.OwnerId` as the single record of ownership, `Access` as the authority on visibility, the inbox as a project, personal stars and the read-only demo. The masonry wall stays dropped.

## Protect edits first (F3, R8)

[ItemDialog](../../src/Mortar.Web/Components/Shared/ItemDialog.razor.cs) compares the text boxes with the last item it loaded. A second tab can change the notes while the first dialog is open. Starring the item in the first tab reloads the item but keeps the text boxes. On closing, the old notes can look like a new edit even though the user never touched them.

An `ItemDraft` would track what the user actually edited.

- Remember the original title and notes separately. Refresh untouched fields on reload. Keep the original and the local text for a field the user has edited.
- Save only edited fields. Check each against its original value as part of the write. A title change and a notes change from different tabs should both succeed. If the stored notes already match the draft, there is nothing left to save.
- If the stored notes and the draft have both changed differently, show both versions and let the user copy their draft, use the stored version or explicitly replace it. This is a local editing rule. [D12](foundation.md#decisions) concerns provider sync.
- Coordinate blur, Save, close and Back so an older save cannot finish over a newer one. Keep text typed during a save. A conflict detected during navigation needs a recovery path after the dialog is gone. Try a draft held in the circuit and check how Back behaves before choosing a longer lifetime.

[ItemService](../../src/Mortar.Services/ItemService.cs) can currently return normally after finding no editable row. Only show “Saved” after confirmation. Where the distinction affects the user, return `Saved`, `Unchanged`, `Conflict`, `Unavailable` or `ReadOnly`. Use the same unavailable response for a missing item and lost access. A bulk action should report how many changed and how many were skipped.

## What belongs to an item, a project or a user

| Where the information belongs | What it describes |
|---|---|
| Item | Owner, creator, title, Mortar notes, completion and archive |
| Project | Owner, name, colour, members and available labels |
| Item in a project | Membership and the labels applied there |
| Individual user | Stars, views, arrangements, saved searches and settings |
| External source, from M4 | Remote identity, description and synchronisation state |

### Proposed relationships

Today [the schema](../../sql/001-initial.sql) links an item to projects and labels independently. The service has to remove a project's labels when an item leaves. Try this shape against LocalDB.

| Table | Key | Relationship to enforce |
|---|---|---|
| `ItemProjects` | `(ItemId, ProjectId)` | One row per item and project pair. Map it as an explicit entity. |
| `ItemProjectLabels` | `(ItemId, ProjectId, LabelId)` | `(ItemId, ProjectId)` must exist in `ItemProjects` and `(ProjectId, LabelId)` in `Labels`. |

The second foreign key needs a matching unique key on `Labels`. To enforce a common owner, try adding `OwnerId` to `ItemProjects` with foreign keys to `Items (Id, OwnerId)` and `Projects (Id, OwnerId)`. Weigh the extra unique keys against the protection they give. Check deletion paths in SQL Server before choosing cascades. Only add placement dates, attribution or ordering when a feature uses them.

Keep one operation responsible for placement changes, including those caused by [deleting a project](../../src/Mortar.Services/ProjectService.cs). It must consider even the projects hidden from the editor. Remove the inbox placement when an item is filed and restore it when its last ordinary project goes. Test two people removing the last two ordinary projects from the same item at once. After both removals the item should be in its owner's inbox exactly once.

### Database migration by SQL

For a substantial redesign, **rename the old tables, create the replacements and copy the data directly in SQL**, as the maintainer suggested. A small additive change can still use `ALTER TABLE`. A separate fresh database remains an option if a rehearsal shows it would be simpler.

1. **Rehearse on a copy at version 7.** Add test data for two users with different card orders, an item in both a private and a shared project, same-named labels in both, stars, views and archived items. For the real transfer, pause writes and take a restorable backup first.
2. **Set the old tables aside.** Check foreign keys in both directions. Begin the transaction before renaming tables to predictable names such as `Legacy_ItemProjects` and `Legacy_ItemLabels`. Free any constraint names needed by the replacements. Keep unaffected tables in place.
3. **Create and copy in dependency order.** Use explicit column lists in `INSERT ... SELECT`. Preserve existing IDs where possible and check the next generated IDs. Carry any remapped IDs through all references, including settings. Preserve sign-in records and Data Protection keys. The demo can be rebuilt.
4. **Convert the relationships.** Join `Legacy_ItemLabels.LabelId` to `Labels.Id` to recover `ProjectId`. For example, a label applied in Home DIY stays there even if Shopping has a label with the same name. Report and stop on missing placements or mismatched owners. Build each user's initial card order from both `Projects.Position` and `ProjectMembers.Position` before retiring either column.
5. **Verify before switching over.** Point live dependencies at the replacements and isolate the old tables from live writes. Compare counts and assignments in both directions. Check inbox membership, private labels, member access, stars, views, settings and card order. Roll back on any mismatch.
6. **Try the new app.** After the transaction commits, check sign-in and item creation before reopening writes. If those checks fail, restore the backup and previous app together. Retire old tables in a separate reviewed step after verification.

Keep the numbered SQL history and committed scripts intact. Update `SchemaVersions` in the same transaction as each conversion. Prefer one sequence that works on empty and populated databases. Assign script numbers when the steps are settled. [CSV export](../../src/Mortar.Services/ItemTransferService.cs) flattens label names across projects and omits account and layout data, so use the database as the transfer source.

## Services and components (F2, F5, F9, F10, R12)

Split by responsibility as each area changes. Group related files under Items, Projects, Cards, Search and Users. In the web project, keep only genuinely shared controls in `Components/Shared`.

| Proposed responsibility | Example |
|---|---|
| `ItemQueries` | Return `ItemSummary` for a row and `ItemDetails` for the dialog. Include the current user's star and permissions explicitly. |
| `ItemService` | Capture and change the shared fields of an item. Report the outcome. |
| `ItemPlacementService` | Apply the inbox, owner and label rules to moves, removals and project deletion. |
| `BoardQueries` | Load visible projects, item IDs per card and one summary per distinct item on the board. |
| `CardArrangementService` | Load, validate, move and reset a user's arrangements independently of project editing. |

Start with the board. [ProjectCard](../../src/Mortar.Web/Components/Shared/ProjectCard.razor.cs) currently updates its own item after a tick. Let the page apply the confirmed result once by item ID and redraw every occurrence in place. Extract `CardItem` and a common `DoneTick`, including the demo's refused tick. Keep permissions for a particular project separate from permission to edit the shared item.

Measure a board with many projects and long notes before adding a cache or storing previews. Keep the full Markdown available for the dialog and for copying selected items. Recheck access in the service on every change.

[CSV export](../../src/Mortar.Web/Export/ExportEndpoints.cs) already has to initialise Blazor authentication state by hand. Move the responsibility for identifying the caller to the page, endpoint or trusted job boundary. Services should receive the caller and the allowed scope of the operation. Keep the demo guard and `Access` checks on every path. A job for one connection must be limited to its linked project.

## Refinements to the planned features

### Cards (R1 to R7)

Keep the movable inbox, the per-user, per-view arrangements by column count, the JSON columns and the fallback rules in [R1 to R7](m3-rework.md#proposed-decisions). Keep the menu equivalent for every drag.

- Hold quick-add drafts by project ID on the page so changing columns or resizing preserves them. Make Reset reachable on a phone, where the [Layout menu](../../src/Mortar.Web/Components/Shared/CardOptions.razor) is hidden.
- Resolve the saved IDs against the projects visible in the current view. Ignore duplicates and unavailable projects, recover from malformed JSON and place new projects by R5. A stored ID never grants access.
- If two tabs move cards in the same arrangement, detect a stale save and offer to reload. Different column counts stay independent. Decide whether a named default order makes the initial migration clearer than the zero-column row in R6.

### Completion, archive and deletion (R9, R10)

Set `DoneAt` and `ArchivedAt` only on a transition. Clear the corresponding time on reopening or restoring. Repeating a command leaves the time alone. A personal star or an unchanged write leaves `UpdatedAt` alone too. Preserve known historical times and treat `UpdatedAt` as an estimate for legacy flags. Sort the archive by most recently archived first.

Keep permanent deletion with confirmation for the owner, including bulk deletion from the archive. Say that deletion affects every project holding the item. An editor may archive. Cover the new data in account deletion, demo rebuilds and CSV round trips.

### Saved searches (F6, R11)

Keep a card view as a set of projects. A saved search has a name and query text. Consider an optional project ID when starting from a project's page. With two projects called Website, typing `project:website login` should search both. Narrowing one Website project to “login” should stay in that project through a rename. If access is lost or the project is deleted, show that the scoped search is unavailable. Clearing the scope explicitly lets the user search everywhere.

## Changes from elsewhere (F4, M4 and M5)

In M3 let [ChangeNotifier](../../src/Mortar.Services/ChangeNotifier.cs) identify what changed and which visible items need updating within the circuit. Update ticks and counts in place. An incoming item can wait behind a “New items” prompt while somebody is typing or dragging. Protect an open draft and recheck visibility when access changes. Exercise these responses with simulated notifications. Leave delivery between users, tabs and app instances for the live pages plan.

Keep [one external home per item](foundation.md#decisions). Mortar notes stay visible to members who can see the item and remain separate from its external description. Plan the following before M4 starts pushing changes.

- **Authority.** An editor of Shopping can change a shared item that also belongs to a private, linked project. Require explicit authority through the linked project before sending an edit out. A later background job must honour that decision too. Keep the private project's identity and remote details hidden from that editor.
- **Fields.** Decide which title and completion changes may travel in each direction. Keep the issue description separate and track changes per synchronised field. Personal stars, layouts and local notes stay out of the payload.
- **Lifecycle.** Distinguish deleting locally, ignoring future imports, disconnecting and closing remotely. Settle what a later import does with a locally deleted item. Replaying an import should never create duplicates.

Leave provider tables and clients for M4. Start with GitHub import, then push, then webhooks. Use the same boundaries for Azure DevOps in M5.

## Proposed order of work

Each step can be reviewed separately. The checks below describe what to prove during implementation.

| Step | Work | Check |
|---|---|---|
| 3.1 | Protect drafts and report save outcomes | Two tabs, a star during editing, concurrent notes, lost access, Save and Back |
| 3.2 | Add upgrade and concurrency tests | Build an empty LocalDB database and rehearse a populated version 7 conversion |
| 3.3 | Map placements and project labels | Reject mismatched links, remove the last two placements concurrently and test project deletion |
| 3.4 | Separate queries, changes and caller identity | Compare owner, editor, viewer, demo and export behaviour |
| 3.5 | Share board state and simplify components | Pass the white paint example without moving either row |
| 3.6 | Arrange cards | Exercise different widths, views, empty columns, reset, same-width edits and retained drafts |
| 3.7 | Add timestamps and permanent deletion | Check repeated commands, archive order, mixed permissions and cleanup |
| 3.8 | Save searches | Check duplicate names, rename and revoked access |
| 3.9 | Refine notifications and settle integration rules | Simulate incoming edits and review the shared item in a private linked project |
| 3.10 | Shorten the instructions and review the architecture | Keep conventions and links in the instructions, put detailed reasons beside the code |

The instruction cleanup can move earlier. The first independent change is the lost-edit fix. Before the database work, review the proposed keys and deletion paths against a copy of the data and decide which tables to replace. The [current M3 plan](m3-rework.md) stays as it is until the feedback has been reviewed.

**Review so far.** The findings come from reading the services, components, SQL scripts and tests. The document links and file formatting were checked. The scenarios and SQL transfer above still need to be exercised.