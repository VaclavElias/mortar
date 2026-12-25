# M3 feedback v2, checks before implementation

**Second review, 2026-12-25.** The [merged M3 plan](m3-rework.md) covers all six agreed directions. Keep its ten steps. These are proposed amendments to individual steps. No implementation has started.

**The main change I would make is to R15.** Keep `Items.Version` for text edits. Spell out how a placement change also updates the item. Otherwise two successful removals can still leave an item outside every project, including its inbox.

## 1. Protect the first release that adds the version column

[Step 1](m3-rework.md#steps) changes how every tracked update to an item behaves. A tick can race a notes save even before the new board and service split arrive. EF Core checks a concurrency token on tracked updates and deletes and reports a conflict when the expected row no longer matches. [EF Core concurrency](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)

Bring one test with two database contexts forward from step 2. Make both operations read the same version, let one commit, then release the other. Starting two tasks together can pass without ever exercising the retry.

- **A tick and a notes edit.** Both should survive in either order. Retry the intended command, such as “set done”, against freshly loaded state. Bound retries, check access again and keep the draft on failure. An unrelated tick should never force a choice between two texts.
- **A conflict followed by a third edit.** “Replace” should replace the version of the text the user just saw. If another edit arrived while they were choosing, show it before overwriting it. If the stored text already equals the draft, clear the unsaved indicator without another write.
- **An editor loses access.** Pause a save after the editable item is loaded. Revoke the editor's only grant and commit the revocation before the update. A change to [membership](../../src/Mortar.Services/SharingService.cs) can leave `Items.Version` unchanged. Check edit rights at the write itself, for example with an update conditional on both `EditableBy` and the version. Return `Unavailable` without showing the current stored text if access has gone.

[ItemDialog](../../src/Mortar.Web/Components/Shared/ItemDialog.razor.cs) saves on close and disposal. [Escape and a backdrop click](../../src/Mortar.Web/Components/Shared/ModalDialog.razor.js) can close the native dialog before the save answers. Exercise those paths as well as Save and Back. Keep one recoverable draft on conflict and prevent disposal from silently retrying a rejected edit. A circuit-held draft can only be offered again while that circuit survives.

## 2. Close the gap between a placement and its item

In [the placement design](m3-rework.md#placement-in-the-database), the composite keys enforce a common owner and valid label assignments. Narrow the claim in A1 that the database enforces S8 to S10. Visibility of private projects (S9) still depends on `Access` and the read models. Restoring the inbox (S10) still depends on the operation that removes a placement.

**What I checked.** A small, isolated EF Core 11.0.1 SQL Server model accepted both foreign keys sharing `OwnerId` and both label assignment keys sharing `ProjectId`. Explicit `HasForeignKey` and `HasPrincipalKey` mappings produced the expected SQL without shadow properties. Temporary keys propagated through a new item, project, label and both links. Start with the full mapping in step 6.

With all existing IDs set explicitly, removing a tracked placement marked the placement and its label assignment `Deleted`. The item remained `Unchanged`. A SQL Server row version advances on a write to the row that carries it. [SQL Server rowversion](https://learn.microsoft.com/en-us/sql/t-sql/data-types/rowversion-transact-sql?view=sql-server-ver17)

| Step 6 scenario | Expected result and suggested implementation |
|---|---|
| Remove Shopping and Home DIY concurrently from the same item. | Each real placement change includes a version-checked update of the item in the same transaction. The losing operation reloads all placements, including hidden ones, and reapplies the removal. Exactly one inbox placement remains. Repeat with a fixed clock so correctness cannot depend on `UpdatedAt` changing. |
| Pause [project deletion](../../src/Mortar.Services/ProjectService.cs) after reading the project's items, then capture or move another item into it. | Serialise additions to the project against its deletion, from the first read of its placements through commit. Either the addition is refused or the new item survives in its rightful place. Checking versions of the original items cannot cover a newly added one. |
| Delete an assigned label while somebody assigns it again. | Remove assignments and the label together. If deletion fails, preserve the assignments. Use one transaction if [LabelService](../../src/Mortar.Services/LabelService.cs) uses two direct delete calls. [EF Core direct deletes](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete#transactions) |

Run these cases against Mortar's real mappings and numbered scripts. The isolated check generated SQL and inspected tracked state without connecting to a database. Saving, converting an existing database and concurrent writes remain untested.

## 3. Mark the releases that need a coordinated switch

Keep [R20's in-place scripts](m3-rework.md#converting-the-database). The proposed `ItemProjectLabels` can coexist with `ItemLabels` during the transfer. Keep the maintainer's rename-and-copy option for a replacement that needs the original name.

| Step | Add to the conversion check |
|---|---|
| 4 | Before dropping the position columns, compare the exact project sequence for each user with [today's board order](../../src/Mortar.Services/ProjectService.cs), including the inbox, shared projects and ties. |
| 6 | **Switch the app and schema together even though `ItemLabels` remains.** The old mapping omits the new required `ItemProjects.OwnerId` and writes labels to the old table. Stop the old writers before copying. Compare both sets of `(ItemId, ProjectId, LabelId)` triples in both directions. Once the new app writes, the old table is no longer a rollback source. |
| 7 | Check that the old version has been retired before dropping `ItemLabels`. [Script 001](../../sql/001-initial.sql) also creates `IX_Items_OwnerId_IsArchived` and defaults on both flags. Account for those dependencies when replacing the flags and review the equivalent index for `ArchivedAt`. |

Step 2 should rehearse an upgrade with writes **between** releases. After step 6, add a new label assignment and remove a migrated one. Run step 7 and verify both changes survived. Also inject one invalid old assignment and check that the failed step 6 leaves both data and `SchemaVersions` at the previous version.

## 4. Settle three small user-visible decisions

### What belongs on each card (steps 3 and 9)

Take the plan's suggestion to show a project's own labels on its card. Keep one title and completion state per item. Look up the badges and permission to label by `(ProjectId, ItemId)`. Cross-project lists can still show all visible labels.

Extend [the paint example](m3-rework.md#the-test) with a member who sees both projects. Give the paint a blue “urgent” in Shopping and a red “urgent” in Home DIY. Show the correct colour on each card. The item contributes one to the sidebar's “urgent” count while open and zero once ticked. Remove access to Home DIY while Shopping remains visible. The paint stays and only the blue badge remains visible to that member. Check the member's view on reload until delivery across circuits exists.

Bring the confirmed tick result into step 3. Today [ProjectCard](../../src/Mortar.Web/Components/Shared/ProjectCard.razor.cs) flips the local value after awaiting the service. Apply the returned value by item ID. When step 9 adds notifications, receiving the same result twice must leave both cards in the same state.

### Two tabs arranging cards (step 4)

Let the later move win. A stale tab writing an entire layout can undo several earlier moves. Prefer applying just the move to the latest arrangement. If keeping whole-layout writes for simplicity, describe the trade-off in R6. Test two tabs making their first move before a row exists. Allow at most one row per user, view and column count, including “All”, and at most one default per user. Give equal change times a deterministic tie-breaker for R4.

### A project search that survives a rename (step 8)

[SearchBox](../../src/Mortar.Web/Components/Layout/SearchBox.razor.cs) currently puts the project name into the query text. [SearchAddress](../../src/Mortar.Web/Components/Shared/SearchAddress.cs) carries just `q` and [Search](../../src/Mortar.Web/Components/Pages/Search.razor) keys the list by text alone. Store and navigate with the project ID separately from the words, for example `/search?projectId=42&q=login`. Include both in the list key. Render the current project name from the ID. A manually typed `project:website` remains a name search.

Switch between two Website searches with identical words, rename one project, then delete it. Its saved search should remain unavailable until the user clears the scope. Converting a deleted ID to an ordinary empty scope would silently search everywhere. Preserve the current archive rule too. A project scope excludes archived items unless `in:archive` is requested.

## 5. Keep the existing safeguards through the service split

- Keep the caller in the scope as R12 proposes. Let the trusted entry point initialise it. Give each background job its own scope. Test a missing caller and two different callers in succession.
- [ReadOnlyUserTests](../../tests/Mortar.Tests/Services/ReadOnlyUserTests.cs) discovers methods on a fixed list of services. Include new writing services as they land and extend its before-and-after snapshot to cover arrangements, placements, label assignments and saved searches.
- Cover new personal records in [UserData](../../src/Mortar.Services/UserData.cs) and account tests. Deleting a view clears just its arrangements. Clearing personal data removes the user's arrangements and searches while preserving their memberships in other people's projects. Check demo rebuilds too.

Keep the board and read models ahead of the placement conversion, as proposed in the [merge review](m3-rework.md#where-the-merge-departs-from-the-feedback). Keep folder moves small and preserve the authorisation inherited from [Pages/_Imports.razor](../../src/Mortar.Web/Components/Pages/_Imports.razor). Delivery across circuits and provider work can stay in their later plans.