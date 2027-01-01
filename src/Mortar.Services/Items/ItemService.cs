using Microsoft.EntityFrameworkCore.Query;

namespace Mortar.Services;

/// <summary>
/// Captures items, changes what an item is wherever it is, its text, done, archived and the user's star, and
/// deletes one for good, for the signed-in user: the user's own items and those of the projects shared with the
/// user. Every change starts from <see cref="Access"/> and says how it ended (<see cref="ChangeOutcome"/>): one
/// that found nothing it may change says so, and does not pass for one that worked. A captured item is announced
/// as <see cref="DataChange.ItemCaptured"/> and a change to one that exists, its deletion too, as
/// <see cref="DataChange.Items"/>, each with the items it is about, and only when something was stored. Where
/// several items were asked for, the notice names them all: which of them were written is not known, and a page
/// reads what is stored. Reading items is <see cref="ItemQueries"/>,
/// and where an item is and the labels it carries there are <see cref="ItemPlacementService"/>'s.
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

        changes.Notify(new ChangeNotice(DataChange.ItemCaptured) { ItemIds = [item.Id] });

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

        if (isWritten) changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [checkedEdit.ItemId] });

        return result;
    }

    /// <summary>
    /// Marks an item done, or not done, and says how that ended and what is stored now: the answer a page takes in
    /// wherever it shows the item (<see cref="ItemDoneResult"/>). An item that is so already is left as it is,
    /// and nothing is said of one that is gone or not the user's to change.
    /// </summary>
    public async Task<ItemDoneResult> SetDoneAsync(int itemId, bool isDone, CancellationToken token = default)
    {
        var outcome = (await SetDoneAsync([itemId], isDone, token)).Outcome;

        return new ItemDoneResult(outcome, itemId, outcome is ChangeOutcome.Saved or ChangeOutcome.Unchanged ? isDone : null);
    }

    /// <summary>
    /// Marks several items done, or not done, at once, and says how many it changed and how many it passed over.
    /// An item is done from the moment it is ticked (<see cref="Item.DoneAt"/>) until the tick is taken off.
    /// </summary>
    public Task<ItemsChangeResult> SetDoneAsync(IReadOnlyCollection<int> itemIds, bool isDone, CancellationToken token = default) =>
        ChangeAsync(
            itemIds,
            items => items.Where(item => item.DoneAt.HasValue != isDone),
            (setters, now) => setters.SetProperty(item => item.DoneAt, isDone ? now : null),
            token);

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
            changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [itemId] });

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

        changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = [itemId] });

        return ChangeOutcome.Saved;
    }

    /// <summary>
    /// Stars several items for the signed-in user, or takes that user's stars off, at once, and says how many it
    /// changed and how many it passed over: those that are so already and those the user does not see.
    /// </summary>
    public async Task<ItemsChangeResult> SetStarredAsync(IReadOnlyCollection<int> itemIds, bool isStarred, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemsChangeResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var ids = itemIds.Distinct().ToList();
        int changed;

        if (isStarred)
        {
            var unstarred = await context.Items
                .VisibleTo(userId)
                .Where(item => ids.Contains(item.Id) && !item.Stars.Any(star => star.UserId == userId))
                .Select(item => item.Id)
                .ToListAsync(token);
            context.ItemStars.AddRange(unstarred.Select(itemId => new ItemStar { ItemId = itemId, UserId = userId }));

            try
            {
                changed = await context.SaveChangesAsync(token);
            }
            catch (DbUpdateException)
            {
                // One of them was starred in another window at the same moment, or went: none is starred by
                // this call, and the next press stars what is left.
                return ItemsChangeResult.Of(0, ids.Count);
            }
        }
        else
        {
            changed = await context.ItemStars.Where(star => star.UserId == userId && ids.Contains(star.ItemId)).ExecuteDeleteAsync(token);
        }

        if (changed > 0) changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = ids });

        return ItemsChangeResult.Of(changed, ids.Count - changed);
    }

    /// <summary>
    /// Archives an item, or moves it out of the archive. A page asks this for one item and does not write
    /// <c>[item.Id]</c> for the method below: the compiler makes a type for that in the page's assembly, outside
    /// every namespace, which NDepend reports as a cycle of namespaces (ND1401).
    /// </summary>
    public async Task<ChangeOutcome> SetArchivedAsync(int itemId, bool isArchived, CancellationToken token = default) =>
        (await SetArchivedAsync([itemId], isArchived, token)).Outcome;

    /// <summary>
    /// Archives several items, or moves them out of the archive, at once, and says how many it changed and how
    /// many it passed over. An item is archived from that moment (<see cref="Item.ArchivedAt"/>) until it is moved out.
    /// </summary>
    public Task<ItemsChangeResult> SetArchivedAsync(IReadOnlyCollection<int> itemIds, bool isArchived, CancellationToken token = default) =>
        ChangeAsync(
            itemIds,
            items => items.Where(item => item.ArchivedAt.HasValue != isArchived),
            (setters, now) => setters.SetProperty(item => item.ArchivedAt, isArchived ? now : null),
            token);

    /// <summary>
    /// Deletes an item for good: it goes from every project that holds it, with its labels there, everybody's
    /// star and its subtasks. Only the item's owner deletes; an editor of a project that holds it archives it, which can be undone.
    /// The item need not be archived: a list's bar offers the deletion in the archive, the item's dialog anywhere.
    /// </summary>
    public async Task<ChangeOutcome> DeleteAsync(int itemId, CancellationToken token = default) =>
        (await DeleteAsync([itemId], token)).Outcome;

    /// <summary>
    /// Deletes several items for good, at once, and says how many it deleted and how many it passed over: those
    /// that are gone already and those the user does not own.
    /// </summary>
    public async Task<ItemsChangeResult> DeleteAsync(IReadOnlyCollection<int> itemIds, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemsChangeResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        // An item's places, the labels on them and its stars go with its row, by the database's keys. Its subtasks
        // have no such key and go first, in the same transaction, so that an item is not left without them.
        await using var transaction = await context.Database.BeginTransactionAsync(token);

        await context.Items.OwnedBy(userId).Where(item => item.ParentId != null && itemIds.Contains(item.ParentId.Value)).ExecuteDeleteAsync(token);
        var deleted = await context.Items.OwnedBy(userId).Where(item => itemIds.Contains(item.Id)).ExecuteDeleteAsync(token);

        await transaction.CommitAsync(token);

        if (deleted > 0) changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = itemIds });

        return ItemsChangeResult.Of(deleted, itemIds.Distinct().Count() - deleted);
    }

    // Whether the user's star is on an item, or null when the item is gone or the user does not see it.
    private static Task<bool?> HasStarAsync(MortarDbContext context, int itemId, int userId, CancellationToken token) =>
        context.Items
            .VisibleTo(userId)
            .Where(item => item.Id == itemId)
            .Select(item => (bool?)item.Stars.Any(star => star.UserId == userId))
            .SingleOrDefaultAsync(token);

    // Makes a change to the items the user may change, as one statement that takes only those of them that are not
    // so yet: an item that is so already is not written and keeps its times, however often the command is given
    // and from however many windows at once. An item that is gone, or that the user may not change, is passed
    // over without an error and counted: the list is simply out of date.
    private async Task<ItemsChangeResult> ChangeAsync(
        IReadOnlyCollection<int> itemIds,
        Func<IQueryable<Item>, IQueryable<Item>> notSoYet,
        Action<UpdateSettersBuilder<Item>, DateTime> change,
        CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemsChangeResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var asked = itemIds.Distinct().Count();
        var items = context.Items.EditableBy(userId).Where(item => itemIds.Contains(item.Id));
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var changed = await notSoYet(items).ExecuteUpdateAsync(
            setters =>
            {
                change(setters, now);
                setters.SetProperty(item => item.UpdatedAt, now);
            },
            token);

        if (changed > 0) changes.Notify(new ChangeNotice(DataChange.Items) { ItemIds = itemIds });

        // An item that was not written is so already, or it is not the user's to change: what is there now says which.
        var available = changed == asked ? asked : Math.Max(changed, await items.CountAsync(token));

        return ItemsChangeResult.Of(changed, asked - available);
    }
}