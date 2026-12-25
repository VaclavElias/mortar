namespace Mortar.Services;

/// <summary>
/// Captures items and changes what an item is wherever it is, its text, done, archived and the user's star, for
/// the signed-in user: the user's own items and those of the projects shared with the user. Every change starts
/// from <see cref="Access"/> and says how it ended (<see cref="ChangeOutcome"/>): one that found nothing it may
/// change says so, and does not pass for one that worked. A captured item is announced as
/// <see cref="DataChange.ItemCaptured"/> and a change to one that exists as <see cref="DataChange.Items"/>, and
/// only when something was stored. Reading items is <see cref="ItemQueries"/>, and where an item is and the
/// labels it carries there are <see cref="ItemPlacementService"/>'s.
/// </summary>
public class ItemService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    /// <summary>
    /// Adds an item to the user's inbox from the text as it was typed, which is a title and can go on
    /// with a list for the notes (<see cref="CapturedText"/>).
    /// </summary>
    public Task<ItemSummary> CaptureAsync(string text, CancellationToken token = default) =>
        CaptureInAsync(text, null, token);

    /// <summary>
    /// Adds an item from the text as it was typed straight to a project the user owns or is an editor of.
    /// The item is the project owner's, whoever adds it.
    /// </summary>
    public Task<ItemSummary> CaptureAsync(string text, int projectId, CancellationToken token = default) =>
        CaptureInAsync(text, projectId, token);

    // Captures into a project, or into the user's inbox when none is given.
    private async Task<ItemSummary> CaptureInAsync(string text, int? projectId, CancellationToken token)
    {
        var captured = CapturedText.Of(text);
        var title = RequiredText.Trim(captured.Title, Item.TitleMaxLength, "title");
        var userId = currentUser.GetIdForCreating();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        // A project is read locked, so that it is not deleted while the item is added to it: a deletion that came
        // first is over by now, and the project is not found. An inbox goes only with its user.
        var places = projectId is { } id ? context.LockedProject(id) : context.Projects.Where(project => project.IsInbox);
        var project = await places.EditableBy(userId).WithMembershipOf(userId).SingleOrDefaultAsync(token)
            ?? throw new InvalidOperationException("The project to add the item to is gone, or you may only look at it. Reload the page.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new Item { OwnerId = project.OwnerId, CreatedById = userId, Title = title, Body = captured.Body, CreatedAt = now, UpdatedAt = now };
        ItemPlaces.Place(item, project);

        context.Items.Add(item);
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        changes.Notify(DataChange.ItemCaptured);

        return item.ToSummary(userId);
    }

    /// <summary>
    /// Stores what the user edited of an item's title and of its notes, which are Markdown, each by itself, and
    /// says how it ended. A text the user did not touch is not written, so a title changed in one place and notes
    /// changed in another both stay. A text that somebody else changed since the edit began is not overwritten:
    /// the save is a <see cref="ChangeOutcome.Conflict"/> and hands back what is stored (<see cref="ItemTextWriter"/>).
    /// The title is trimmed and must not be empty.
    /// </summary>
    public async Task<ItemTextResult> SaveTextAsync(ItemTextEdit edit, CancellationToken token = default)
    {
        var checkedEdit = ItemTextWriter.Checked(edit);

        if (currentUser.GetIdForWriting() is not { } userId) return new ItemTextResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var (result, isWritten) = await ItemTextWriter.WriteAsync(context, userId, checkedEdit, timeProvider.GetUtcNow().UtcDateTime, token);

        if (isWritten) changes.Notify(DataChange.Items);

        return result;
    }

    /// <summary>
    /// Marks an item done, or not done, and says how that ended and what is stored now: the answer a page takes in
    /// wherever it shows the item (<see cref="ItemDoneResult"/>). An item that is so already is left as it is,
    /// and nothing is said of one that is gone or not the user's to change.
    /// </summary>
    public async Task<ItemDoneResult> SetDoneAsync(int itemId, bool isDone, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemDoneResult(ChangeOutcome.ReadOnly, itemId);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await context.Items.EditableBy(userId).SingleOrDefaultAsync(item => item.Id == itemId, token);

        if (item is null) return new ItemDoneResult(ChangeOutcome.Unavailable, itemId);

        if (item.IsDone == isDone) return new ItemDoneResult(ChangeOutcome.Unchanged, itemId, isDone);

        item.IsDone = isDone;
        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Items);

        return new ItemDoneResult(ChangeOutcome.Saved, itemId, isDone);
    }

    /// <summary>
    /// Marks several items done, or not done, at once, and says how many it changed and how many it passed over.
    /// </summary>
    public Task<ItemsChangeResult> SetDoneAsync(IReadOnlyCollection<int> itemIds, bool isDone, CancellationToken token = default) =>
        ChangeAsync(itemIds, item => item.IsDone = isDone, token);

    /// <summary>
    /// Stars an item for the signed-in user, or takes that user's star off. A star is a person's own mark:
    /// whoever sees an item can star it, a viewer too, and it changes nothing of the item for anybody else.
    /// </summary>
    public async Task<ChangeOutcome> SetStarredAsync(int itemId, bool isStarred, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return ChangeOutcome.ReadOnly;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var hasStar = await HasStarAsync(context, itemId, userId, token);

        if (hasStar is null) return ChangeOutcome.Unavailable;
        if (hasStar == isStarred) return ChangeOutcome.Unchanged;

        if (!isStarred)
        {
            await context.ItemStars.Where(star => star.ItemId == itemId && star.UserId == userId).ExecuteDeleteAsync(token);
            changes.Notify(DataChange.Items);

            return ChangeOutcome.Saved;
        }

        context.ItemStars.Add(new ItemStar { ItemId = itemId, UserId = userId });

        try
        {
            await context.SaveChangesAsync(token);
        }
        catch (DbUpdateException)
        {
            // The star was given in another window at the same moment, or the item went: what is stored now says which.
            return await HasStarAsync(context, itemId, userId, token) is null ? ChangeOutcome.Unavailable : ChangeOutcome.Unchanged;
        }

        changes.Notify(DataChange.Items);

        return ChangeOutcome.Saved;
    }

    /// <summary>
    /// Archives an item, or moves it out of the archive.
    /// </summary>
    public async Task<ChangeOutcome> SetArchivedAsync(int itemId, bool isArchived, CancellationToken token = default) =>
        (await SetArchivedAsync([itemId], isArchived, token)).Outcome;

    /// <summary>
    /// Archives several items, or moves them out of the archive, at once, and says how many it changed and how
    /// many it passed over.
    /// </summary>
    public Task<ItemsChangeResult> SetArchivedAsync(IReadOnlyCollection<int> itemIds, bool isArchived, CancellationToken token = default) =>
        ChangeAsync(itemIds, item => item.IsArchived = isArchived, token);

    // Whether the user's star is on an item, or null when the item is gone or the user does not see it.
    private static Task<bool?> HasStarAsync(MortarDbContext context, int itemId, int userId, CancellationToken token) =>
        context.Items
            .VisibleTo(userId)
            .Where(item => item.Id == itemId)
            .Select(item => (bool?)item.Stars.Any(star => star.UserId == userId))
            .SingleOrDefaultAsync(token);

    // Makes a change to the items the user may change and stores those it made a difference to. An item that is
    // gone, or that the user may not change, is passed over without an error and counted: the list is simply out of date.
    private async Task<ItemsChangeResult> ChangeAsync(IReadOnlyCollection<int> itemIds, Action<Item> change, CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemsChangeResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items.EditableBy(userId).Where(item => itemIds.Contains(item.Id)).ToListAsync(token);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var changed = 0;

        foreach (var item in items)
        {
            change(item);

            // An item that was so already is not written, and keeps the time of its last change.
            if (context.Entry(item).State != EntityState.Modified) continue;

            item.UpdatedAt = now;
            changed++;
        }

        if (changed > 0)
        {
            await context.SaveChangesAsync(token);

            changes.Notify(DataChange.Items);
        }

        return ItemsChangeResult.Of(changed, itemIds.Distinct().Count() - items.Count);
    }
}