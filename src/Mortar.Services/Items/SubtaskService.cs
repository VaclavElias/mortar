namespace Mortar.Services;

/// <summary>
/// Adds a subtask to an item and deletes one, for the signed-in user. A subtask is an item with a parent
/// (<see cref="Item.ParentId"/>), one level deep, with a title and a tick and nothing else: it is in no project,
/// and whoever sees or changes its parent sees or changes it (<see cref="Access"/>). It is ticked and renamed as
/// any item is, through <see cref="ItemService"/>; only what an item of its own has no like of is here. Each
/// change is announced as <see cref="DataChange.Items"/> with the parent, whose row shows its subtasks.
/// <para>
/// A move writes the moved item's own row first, and only while it has the version that was read, as a change
/// of places does (<see cref="ItemPlacementService"/>): a label or a project put on the item meanwhile is read
/// before the item is made a subtask, and whoever comes after finds a subtask and leaves it alone. The
/// database's key refuses what two moves that meet would leave: a subtask under a subtask.
/// </para>
/// </summary>
public class SubtaskService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    // How often a move is tried when somebody else keeps writing the item it moves.
    private const int MaxWrites = 3;

    /// <summary>
    /// Adds a subtask under an item the user may change, below those it has, and returns it. The text is its
    /// title and nothing is read out of it. Returns null when nothing was added: the item is gone, is a subtask
    /// itself or is not the user's to change, or the user is read only.
    /// </summary>
    public async Task<Subtask?> AddAsync(int parentId, string text, CancellationToken token = default)
    {
        var title = RequiredText.Trim(text, Item.TitleMaxLength, "title");

        if (currentUser.GetIdForWriting() is not { } userId) return null;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var parent = await context.Items
            .EditableBy(userId)
            .OfTheirOwn()
            .Where(item => item.Id == parentId)
            .Select(item => new { item.OwnerId, Last = item.Subtasks.Max(subtask => (int?)subtask.Position) })
            .SingleOrDefaultAsync(token);

        if (parent is null) return null;

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var subtask = new Item { OwnerId = parent.OwnerId, CreatedById = userId, ParentId = parentId, Position = (parent.Last ?? 0) + 1, Title = title, CreatedAt = now, UpdatedAt = now };
        context.Items.Add(subtask);

        try
        {
            await context.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is { } inner && DatabaseErrors.IsBrokenReference(inner))
        {
            // The parent went, or became a subtask itself, since it was read: the database's key refused the row.
            return null;
        }

        changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [parentId, subtask.Id] });

        return new Subtask(subtask.Id, subtask.Title, false);
    }

    /// <summary>
    /// Deletes a subtask for good. Whoever may change its parent may: a subtask is a line of its item, and
    /// has no archive to go to. An item of its own is not deleted here.
    /// </summary>
    public async Task<ChangeOutcome> DeleteAsync(int subtaskId, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return ChangeOutcome.ReadOnly;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var subtasks = context.Items.EditableBy(userId).Where(item => item.Id == subtaskId && item.ParentId != null);
        var parentId = await subtasks.Select(item => item.ParentId).SingleOrDefaultAsync(token);

        if (parentId is null || await subtasks.ExecuteDeleteAsync(token) == 0) return ChangeOutcome.Unavailable;

        changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [parentId.Value, subtaskId] });

        return ChangeOutcome.Saved;
    }

    /// <summary>
    /// Puts an item under another as its subtask, before the given subtask of that parent or, with none given,
    /// below them all. A subtask moves from its parent to the other, or to another place under its own. An item
    /// of its own becomes a subtask and leaves its project: one that has subtasks, notes, labels or several
    /// projects is refused, and the outcome says which. Its star, if it has one, waits for the day it is an
    /// item again.
    /// </summary>
    public async Task<SubtaskMove> MoveUnderAsync(int itemId, int parentId, int? beforeId = null, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return SubtaskMove.ReadOnly;

        if (itemId == parentId || itemId == beforeId) return SubtaskMove.Unavailable;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        // An item that somebody wrote between the read and the write is read again, and judged as it is by then.
        for (var writes = 0; writes < MaxWrites; writes++)
        {
            var moved = await context.Items.AsNoTracking()
                .EditableBy(userId)
                .Where(item => item.Id == itemId && item.ArchivedAt == null)
                .Select(item => new
                {
                    item.OwnerId,
                    item.ParentId,
                    item.Version,
                    HasSubtasks = item.Subtasks.Any(),
                    HasNotes = item.Body != "",
                    HasLabels = item.Placements.Any(placement => placement.Labels.Any()),
                    Places = item.Placements.Count
                })
                .SingleOrDefaultAsync(token);

            var parent = await context.Items.AsNoTracking()
                .EditableBy(userId)
                .OfTheirOwn()
                .Where(item => item.Id == parentId)
                .Select(item => new { item.OwnerId, SubtaskIds = item.Subtasks.OrderBy(subtask => subtask.Position).ThenBy(subtask => subtask.Id).Select(subtask => subtask.Id).ToList() })
                .SingleOrDefaultAsync(token);

            if (moved is null || parent is null || moved.OwnerId != parent.OwnerId) return SubtaskMove.Unavailable;

            if (moved.ParentId is null)
            {
                var refusal = moved switch
                {
                    { HasSubtasks: true } => SubtaskMove.HasSubtasks,
                    { HasNotes: true } => SubtaskMove.HasNotes,
                    { HasLabels: true } => SubtaskMove.HasLabels,
                    { Places: > 1 } => SubtaskMove.InSeveralProjects,
                    _ => SubtaskMove.Moved
                };

                if (refusal != SubtaskMove.Moved) return refusal;
            }

            // The parent's subtasks as they are to stand, the moved one among them.
            var order = parent.SubtaskIds.FindAll(id => id != itemId);
            var index = beforeId is { } before ? order.IndexOf(before) : -1;
            order.Insert(index < 0 ? order.Count : index, itemId);

            if (order.SequenceEqual(parent.SubtaskIds)) return SubtaskMove.Unchanged;

            try
            {
                if (!await WriteMoveAsync(context, (itemId, moved.Version, moved.ParentId is null), (parentId, order), token)) continue;
            }
            catch (Exception exception) when (DatabaseErrors.IsBrokenReference(exception))
            {
                // One of the two became a subtask, or the parent went, since they were read: the database's key refused the move.
                return SubtaskMove.Unavailable;
            }

            int[] touched = moved.ParentId is { } oldParentId ? [itemId, parentId, oldParentId] : [itemId, parentId];
            changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = touched });

            return SubtaskMove.Moved;
        }

        return SubtaskMove.Unavailable;
    }

    /// <summary>
    /// Makes a subtask an item of its own, in the projects its parent is in, with no label. Whoever may change
    /// the parent may. Its owner's projects are read locked first, as for any item that is added to a project,
    /// so none of them is deleted from under it.
    /// </summary>
    public async Task<ChangeOutcome> MakeItemAsync(int subtaskId, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return ChangeOutcome.ReadOnly;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        for (var writes = 0; writes < MaxWrites; writes++)
        {
            var subtask = await context.Items.AsNoTracking()
                .EditableBy(userId)
                .Where(item => item.Id == subtaskId && item.ParentId != null)
                .Select(item => new { item.OwnerId, item.ParentId, item.Version })
                .SingleOrDefaultAsync(token);

            if (subtask is null) return ChangeOutcome.Unavailable;

            await using var transaction = await context.Database.BeginTransactionAsync(token);

            await context.LockedProjectsOf(subtask.OwnerId).Select(project => project.Id).ToListAsync(token);

            var projectIds = await context.ItemProjects.Where(placement => placement.ItemId == subtask.ParentId).Select(placement => placement.ProjectId).ToListAsync(token);
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var written = await context.Items
                .Where(item => item.Id == subtaskId && item.Version == subtask.Version)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ParentId, (int?)null).SetProperty(item => item.Position, 0).SetProperty(item => item.UpdatedAt, now), token);

            if (written == 0 || projectIds.Count == 0) continue;

            context.ItemProjects.AddRange(projectIds.Select(projectId => new ItemProject { ItemId = subtaskId, ProjectId = projectId, OwnerId = subtask.OwnerId }));

            await context.SaveChangesAsync(token);
            await transaction.CommitAsync(token);

            changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [subtaskId, subtask.ParentId!.Value] });

            return ChangeOutcome.Saved;
        }

        return ChangeOutcome.Unavailable;
    }

    // Writes a move in one transaction and says whether it did: not when the moved item was written by somebody
    // else since it was read. An item that becomes a subtask leaves its places, and the parent's subtasks are
    // numbered from the top as they stand now.
    private async Task<bool> WriteMoveAsync(MortarDbContext context, (int Id, byte[] Version, bool WasItem) moved, (int Id, List<int> Order) parent, CancellationToken token)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(token);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var position = parent.Order.IndexOf(moved.Id) + 1;

        var written = await context.Items
            .Where(item => item.Id == moved.Id && item.Version == moved.Version)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ParentId, parent.Id).SetProperty(item => item.Position, position).SetProperty(item => item.UpdatedAt, now), token);

        if (written == 0) return false;

        if (moved.WasItem)
        {
            await context.ItemProjects.Where(placement => placement.ItemId == moved.Id).ExecuteDeleteAsync(token);
        }

        for (var index = 0; index < parent.Order.Count; index++)
        {
            var (siblingId, place) = (parent.Order[index], index + 1);

            if (siblingId == moved.Id) continue;

            await context.Items
                .Where(item => item.Id == siblingId && item.ParentId == parent.Id && item.Position != place)
                .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Position, place), token);
        }

        await transaction.CommitAsync(token);

        return true;
    }
}