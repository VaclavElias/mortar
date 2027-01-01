namespace Mortar.Services;

/// <summary>
/// Adds a subtask to an item and deletes one, for the signed-in user. A subtask is an item with a parent
/// (<see cref="Item.ParentId"/>), one level deep, with a title and a tick and nothing else: it is in no project,
/// and whoever sees or changes its parent sees or changes it (<see cref="Access"/>). It is ticked and renamed as
/// any item is, through <see cref="ItemService"/>; only what an item of its own has no like of is here. Each
/// change is announced as <see cref="DataChange.Items"/> with the parent, whose row shows its subtasks.
/// </summary>
public class SubtaskService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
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
}