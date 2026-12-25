using System.Linq.Expressions;

namespace Mortar.Services;

/// <summary>
/// Captures items and changes them, for the signed-in user: the user's own and those of the projects shared with
/// the user. Every change starts from <see cref="Access"/> and says how it ended (<see cref="ChangeOutcome"/>):
/// one that found nothing it may change says so, and does not pass for one that worked. A captured item is
/// announced as <see cref="DataChange.ItemCaptured"/> and a change to one that exists as
/// <see cref="DataChange.Items"/>, and only when something was stored. Reading items is <see cref="ItemQueries"/>.
/// </summary>
public class ItemService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    /// <summary>
    /// Adds an item to the user's inbox from the text as it was typed, which is a title and can go on
    /// with a list for the notes (<see cref="CapturedText"/>).
    /// </summary>
    public Task<ItemSummary> CaptureAsync(string text, CancellationToken token = default) =>
        CaptureAsync(text, project => project.IsInbox, token);

    /// <summary>
    /// Adds an item from the text as it was typed straight to a project the user owns or is an editor of.
    /// The item is the project owner's, whoever adds it.
    /// </summary>
    public Task<ItemSummary> CaptureAsync(string text, int projectId, CancellationToken token = default) =>
        CaptureAsync(text, project => project.Id == projectId, token);

    private async Task<ItemSummary> CaptureAsync(string text, Expression<Func<Project, bool>> isTarget, CancellationToken token)
    {
        var captured = CapturedText.Of(text);
        var title = RequiredText.Trim(captured.Title, Item.TitleMaxLength, "title");
        var userId = currentUser.GetIdForCreating();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.EditableBy(userId).WithMembershipOf(userId).SingleOrDefaultAsync(isTarget, token)
            ?? throw new InvalidOperationException("The project to add the item to is gone, or you may only look at it. Reload the page.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new Item { OwnerId = project.OwnerId, CreatedById = userId, Title = title, Body = captured.Body, CreatedAt = now, UpdatedAt = now };
        item.Projects.Add(project);

        context.Items.Add(item);
        await context.SaveChangesAsync(token);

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

    /// <summary>
    /// Adds items to another project of their owner's that the user may change, which takes them out of the inbox,
    /// and says how many it added and how many it passed over. An item of another owner than the project's is
    /// passed over: an item stays among its owner's projects.
    /// </summary>
    public Task<ItemsChangeResult> AddToProjectAsync(IReadOnlyCollection<int> itemIds, int projectId, CancellationToken token = default) =>
        ChangeProjectsAsync(itemIds, (item, projects) =>
        {
            var target = projects.Find(project => project.Id == projectId && !project.IsInbox);

            if (target is null) return false;

            if (!item.Projects.Contains(target)) item.Projects.Add(target);

            return true;
        }, token);

    /// <summary>
    /// Puts an item in a project, as <see cref="AddToProjectAsync"/> does, or takes it out of one.
    /// An item left with no project goes back to its owner's inbox.
    /// </summary>
    public async Task<ChangeOutcome> SetInProjectAsync(int itemId, int projectId, bool isIn, CancellationToken token = default)
    {
        if (isIn) return (await AddToProjectAsync([itemId], projectId, token)).Outcome;

        var result = await ChangeProjectsAsync([itemId], (item, projects) =>
        {
            var source = projects.Find(project => project.Id == projectId && !project.IsInbox);

            if (source is null) return false;

            item.Projects.Remove(source);

            return true;
        }, token);

        return result.Outcome;
    }

    /// <summary>
    /// Moves an item from one project to another. Moving it to the inbox only takes it out of the first project:
    /// it shows in the inbox when no other project holds it. An item that has left the first project meanwhile
    /// stays where it is.
    /// </summary>
    public async Task<ChangeOutcome> MoveToProjectAsync(int itemId, int fromProjectId, int toProjectId, CancellationToken token = default)
    {
        var result = await ChangeProjectsAsync([itemId], (item, projects) =>
        {
            var target = projects.Find(project => project.Id == toProjectId);
            var source = projects.Find(project => project.Id == fromProjectId);

            if (target is null || source is null) return false;

            if (source == target || !item.Projects.Contains(source)) return true;

            item.Projects.Remove(source);
            if (!target.IsInbox && !item.Projects.Contains(target)) item.Projects.Add(target);

            return true;
        }, token);

        return result.Outcome;
    }

    /// <summary>
    /// Puts a label on an item or takes it off. Only a label of one of the item's own projects goes on,
    /// and only in a project the user may change.
    /// </summary>
    public async Task<ChangeOutcome> SetLabelAsync(int itemId, int labelId, bool isOn, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return ChangeOutcome.ReadOnly;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await FindEditableAsync(context, itemId, userId, token);

        if (item is null) return ChangeOutcome.Unavailable;

        var onItem = item.Labels.Find(label => label.Id == labelId);

        if ((onItem is not null) == isOn) return ChangeOutcome.Unchanged;

        var projectIds = EditableProjectIds(item, userId);
        var label = onItem ?? await context.Labels.SingleOrDefaultAsync(label => label.Id == labelId && projectIds.Contains(label.ProjectId), token);

        if (label is null || !projectIds.Contains(label.ProjectId)) return ChangeOutcome.Unavailable;

        if (isOn)
        {
            item.Labels.Add(label);
        }
        else
        {
            item.Labels.Remove(label);
        }

        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Items);

        return ChangeOutcome.Saved;
    }

    /// <summary>
    /// Puts the label of a name on an item, as a label dragged from the sidebar asks: the sidebar lists names,
    /// and a label belongs to one project. With a project, which must be one of the item's, that project's label
    /// goes on; without one, the label of every project of the item that has one of that name. Where none has,
    /// the label is made, with the given colour, in the project or else in the first of the item's projects.
    /// </summary>
    public async Task<ChangeOutcome> AddLabelByNameAsync(int itemId, string labelName, Colour colour, int? projectId = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(labelName);

        if (currentUser.GetIdForWriting() is not { } userId) return ChangeOutcome.ReadOnly;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await FindEditableAsync(context, itemId, userId, token);

        if (item is null) return ChangeOutcome.Unavailable;

        var projectIds = EditableProjectIds(item, userId).FindAll(id => projectId is null || id == projectId);

        if (projectIds.Count == 0) return ChangeOutcome.Unavailable;

        // Compared by the database, so a name it holds equal to the dragged one is that label.
        var labels = await context.Labels.Where(label => projectIds.Contains(label.ProjectId) && label.Name == labelName).ToListAsync(token);

        if (labels.Count == 0)
        {
            labels.Add(new Label { ProjectId = projectIds[0], Name = labelName.Trim(), Colour = colour });
        }

        var newLabels = labels.Where(label => label.Id == 0 || item.Labels.All(itemLabel => itemLabel.Id != label.Id)).ToList();

        if (newLabels.Count == 0) return ChangeOutcome.Unchanged;

        item.Labels.AddRange(newLabels);
        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Items);

        return ChangeOutcome.Saved;
    }

    // Whether the user's star is on an item, or null when the item is gone or the user does not see it.
    private static Task<bool?> HasStarAsync(MortarDbContext context, int itemId, int userId, CancellationToken token) =>
        context.Items
            .VisibleTo(userId)
            .Where(item => item.Id == itemId)
            .Select(item => (bool?)item.Stars.Any(star => star.UserId == userId))
            .SingleOrDefaultAsync(token);

    // The item's projects the user may change, lowest id first. The item must have been loaded with WithProjectsAndLabelsFor.
    private static List<int> EditableProjectIds(Item item, int userId) =>
        [.. item.Projects.Where(project => project.RoleOf(userId) >= ProjectRole.Editor).Select(project => project.Id).Order()];

    // An item the user may change, with its projects and labels as the user sees them, or null.
    private static Task<Item?> FindEditableAsync(MortarDbContext context, int itemId, int userId, CancellationToken token) =>
        context.Items
            .EditableBy(userId)
            .WithProjectsAndLabelsFor(userId)
            .SingleOrDefaultAsync(item => item.Id == itemId, token);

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

    // Changes which projects hold each item, then applies the inbox rule: an item in any other project is not
    // in the inbox, and an item in no project is. A label of a project the item has left comes off.
    // The change gets the projects it may work with: those of the item's owner that the user may change,
    // so an item never leaves its owner's projects, and says whether it fits the item at all: an item it does
    // not fit is passed over. The inbox is the owner's, whoever makes the change, and every project and label
    // of the item is loaded, since the rule counts those the user does not see too.
    private async Task<ItemsChangeResult> ChangeProjectsAsync(IReadOnlyCollection<int> itemIds, Func<Item, List<Project>, bool> change, CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return new ItemsChangeResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items
            .EditableBy(userId)
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .AsSplitQuery()
            .Where(item => itemIds.Contains(item.Id))
            .ToListAsync(token);

        var passedOver = itemIds.Distinct().Count() - items.Count;

        if (items.Count == 0) return ItemsChangeResult.Of(0, passedOver);

        // In a shared project the items are its owner's, so the projects and the inbox are looked up per owner.
        var ownerIds = items.Select(item => item.OwnerId).Distinct().ToList();
        var projects = await context.Projects.EditableBy(userId).Where(project => ownerIds.Contains(project.OwnerId)).ToListAsync(token);
        var inboxes = await context.Projects.Where(project => project.IsInbox && ownerIds.Contains(project.OwnerId)).ToDictionaryAsync(project => project.OwnerId, token);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var changed = 0;

        foreach (var item in items)
        {
            var before = item.Projects.ToList();

            if (!change(item, projects.FindAll(project => project.OwnerId == item.OwnerId)))
            {
                passedOver++;
                continue;
            }

            // The inbox rule.
            var inbox = inboxes[item.OwnerId];

            if (item.Projects.Any(project => !project.IsInbox))
            {
                item.Projects.Remove(inbox);
            }
            else if (item.Projects.Count == 0)
            {
                item.Projects.Add(inbox);
            }

            // An item that is where it was is not written, and keeps the time of its last change.
            if (item.Projects.Count == before.Count && item.Projects.TrueForAll(before.Contains)) continue;

            // A label belongs to one project and leaves the item with it.
            item.Labels.RemoveAll(label => item.Projects.All(project => project.Id != label.ProjectId));
            item.UpdatedAt = now;
            changed++;
        }

        if (changed > 0)
        {
            await context.SaveChangesAsync(token);

            // The counts of the projects the items left and came to, and the inbox's, are not right any more.
            changes.Notify(DataChange.Items);
        }

        return ItemsChangeResult.Of(changed, passedOver);
    }
}