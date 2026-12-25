using System.Linq.Expressions;

namespace Mortar.Services;

/// <summary>
/// Captures, lists and changes the items the signed-in user has access to: the user's own and those of the
/// projects shared with the user. Every query starts from <see cref="Access"/>. A captured item is announced
/// as <see cref="DataChange.ItemCaptured"/> and a change to one that exists as <see cref="DataChange.Items"/>.
/// </summary>
public class ItemService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    /// <summary>
    /// Adds an item to the user's inbox from the text as it was typed, which is a title and can go on
    /// with a list for the notes (<see cref="CapturedText"/>).
    /// </summary>
    public Task<Item> CaptureAsync(string text, CancellationToken token = default) =>
        CaptureAsync(text, project => project.IsInbox, token);

    /// <summary>
    /// Adds an item from the text as it was typed straight to a project the user owns or is an editor of.
    /// The item is the project owner's, whoever adds it.
    /// </summary>
    public Task<Item> CaptureAsync(string text, int projectId, CancellationToken token = default) =>
        CaptureAsync(text, project => project.Id == projectId, token);

    private async Task<Item> CaptureAsync(string text, Expression<Func<Project, bool>> isTarget, CancellationToken token)
    {
        var captured = CapturedText.Of(text);
        var title = RequiredText.Trim(captured.Title, Item.TitleMaxLength, "title");
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.EditableBy(userId).SingleOrDefaultAsync(isTarget, token)
            ?? throw new InvalidOperationException("The project to add the item to is gone, or you may only look at it. Reload the page.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new Item { OwnerId = project.OwnerId, CreatedById = userId, Title = title, Body = captured.Body, CreatedAt = now, UpdatedAt = now };
        item.Projects.Add(project);

        context.Items.Add(item);
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.ItemCaptured);

        return item;
    }

    /// <summary>
    /// Returns the items in the inbox that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetInboxAsync(CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => !item.IsArchived).InInboxOf(userId), token);

    /// <summary>
    /// Returns the items of one project that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetProjectItemsAsync(int projectId, CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => !item.IsArchived).InProject(projectId, userId), token);

    /// <summary>
    /// Returns the items of every project that the user starred and that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetStarredAsync(CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => !item.IsArchived).StarredBy(userId), token);

    /// <summary>
    /// Returns the archived items of every project, newest first.
    /// </summary>
    public Task<List<Item>> GetArchiveAsync(CancellationToken token = default) =>
        ListAsync((items, _) => items.Where(item => item.IsArchived), token);

    /// <summary>
    /// Returns the items that carry a label of the given name and are not archived, newest first.
    /// Labels belong to projects, so this gathers the items of every project that has a label of that name.
    /// </summary>
    public Task<List<Item>> GetByLabelAsync(string labelName, CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => !item.IsArchived).WithLabelNamed(labelName, userId), token);

    /// <summary>
    /// Returns the items whose title or body holds every word of the text and that pass each of its filters
    /// (<see cref="SearchQuery"/>), newest first. Words alone find the archived items too; a filter that stands for
    /// a page finds what that page shows. An empty text finds nothing. Capitals count as the database's collation says.
    /// </summary>
    public Task<List<Item>> GetMatchingAsync(string? text, CancellationToken token = default)
    {
        var query = SearchQuery.Of(text);

        return query.IsEmpty ? Task.FromResult(new List<Item>()) : ListAsync((items, userId) => query.ApplyTo(items, userId), token);
    }

    /// <summary>
    /// Counts the user's open items, those neither done nor archived, for the sidebar: in the inbox, starred,
    /// in each project and under each label name. The archive's count is of everything in it.
    /// </summary>
    public async Task<OpenCounts> GetOpenCountsAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects
            .VisibleTo(userId)
            .Select(project => new { project.Id, project.IsInbox, Count = project.Items.Count(item => !item.IsDone && !item.IsArchived) })
            .ToListAsync(token);

        var starred = await context.Items.VisibleTo(userId).StarredBy(userId).CountAsync(item => !item.IsDone && !item.IsArchived, token);
        var archived = await context.Items.VisibleTo(userId).CountAsync(item => item.IsArchived, token);

        // An item that carries a label of one name from two projects counts once, as the label's page lists it once.
        var labels = await context.Labels
            .VisibleTo(userId)
            .SelectMany(label => label.Items.Where(item => !item.IsDone && !item.IsArchived), (label, item) => new { label.Name, item.Id })
            .Distinct()
            .GroupBy(row => row.Name)
            .Select(group => new { Name = group.Key, Count = group.Count() })
            .ToListAsync(token);

        // The database holds two names that differ in capitals equal and may give either, so the names are matched the same way.
        var byLabelName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var label in labels)
        {
            byLabelName[label.Name] = byLabelName.GetValueOrDefault(label.Name) + label.Count;
        }

        return new OpenCounts(
            projects.Where(project => project.IsInbox).Sum(project => project.Count),
            starred,
            archived,
            projects.Where(project => !project.IsInbox).ToDictionary(project => project.Id, project => project.Count),
            byLabelName);
    }

    /// <summary>
    /// Returns an item with its projects and labels, those the user has access to, and with who added it,
    /// or null when it is gone or the user has no access to it.
    /// </summary>
    public async Task<Item?> GetAsync(int itemId, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await context.Items.AsNoTracking()
            .VisibleTo(userId)
            .WithProjectsAndLabelsFor(userId)
            .Include(item => item.CreatedBy)
            .SingleOrDefaultAsync(item => item.Id == itemId, token);

        if (item is not null) Access.SetRoles(item.Projects, userId);

        return item;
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

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return new ItemTextResult(ChangeOutcome.ReadOnly);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var (result, isWritten) = await ItemTextWriter.WriteAsync(context, userId, checkedEdit, timeProvider.GetUtcNow().UtcDateTime, token);

        if (isWritten) changes.Notify(DataChange.Items);

        return result;
    }

    public Task SetDoneAsync(int itemId, bool isDone, CancellationToken token = default) =>
        SetDoneAsync([itemId], isDone, token);

    /// <summary>
    /// Marks several items done, or not done, at once.
    /// </summary>
    public Task SetDoneAsync(IReadOnlyCollection<int> itemIds, bool isDone, CancellationToken token = default) =>
        ChangeAsync(itemIds, item => item.IsDone = isDone, token);

    /// <summary>
    /// Stars an item for the signed-in user, or takes that user's star off. A star is a person's own mark:
    /// whoever sees an item can star it, a viewer too, and it changes nothing of the item for anybody else.
    /// </summary>
    public async Task SetStarredAsync(int itemId, bool isStarred, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        if (!isStarred)
        {
            await context.ItemStars.Where(star => star.ItemId == itemId && star.UserId == userId).ExecuteDeleteAsync(token);
            changes.Notify(DataChange.Items);

            return;
        }

        var canStar = await context.Items.VisibleTo(userId).AnyAsync(item => item.Id == itemId && !item.Stars.Any(star => star.UserId == userId), token);

        if (!canStar) return;

        context.ItemStars.Add(new ItemStar { ItemId = itemId, UserId = userId });

        try
        {
            await context.SaveChangesAsync(token);
        }
        catch (DbUpdateException)
        {
            // The star was given in another window at the same moment, or the item was deleted: there is nothing left to do.
            return;
        }

        changes.Notify(DataChange.Items);
    }

    public Task SetArchivedAsync(int itemId, bool isArchived, CancellationToken token = default) =>
        SetArchivedAsync([itemId], isArchived, token);

    /// <summary>
    /// Archives several items, or moves them out of the archive, at once.
    /// </summary>
    public Task SetArchivedAsync(IReadOnlyCollection<int> itemIds, bool isArchived, CancellationToken token = default) =>
        ChangeAsync(itemIds, item => item.IsArchived = isArchived, token);

    /// <summary>
    /// Adds items to another project of their owner's that the user may change, which takes them out of the inbox.
    /// An item of another owner than the project's is left alone.
    /// </summary>
    public Task AddToProjectAsync(IReadOnlyCollection<int> itemIds, int projectId, CancellationToken token = default) =>
        ChangeProjectsAsync(itemIds, (item, projects) =>
        {
            var target = projects.SingleOrDefault(project => project.Id == projectId && !project.IsInbox);
            if (target is not null && !item.Projects.Contains(target)) item.Projects.Add(target);
        }, token);

    /// <summary>
    /// Puts an item in a project, as <see cref="AddToProjectAsync"/> does, or takes it out of one.
    /// An item left with no project goes back to its owner's inbox.
    /// </summary>
    public Task SetInProjectAsync(int itemId, int projectId, bool isIn, CancellationToken token = default) =>
        isIn
            ? AddToProjectAsync([itemId], projectId, token)
            : ChangeProjectsAsync([itemId], (item, projects) =>
                item.Projects.RemoveAll(project => project.Id == projectId && !project.IsInbox && projects.Contains(project)), token);

    /// <summary>
    /// Moves an item from one project to another. Moving it to the inbox only takes it out of the first project:
    /// it shows in the inbox when no other project holds it.
    /// </summary>
    public Task MoveToProjectAsync(int itemId, int fromProjectId, int toProjectId, CancellationToken token = default) =>
        ChangeProjectsAsync([itemId], (item, projects) =>
        {
            var target = projects.SingleOrDefault(project => project.Id == toProjectId);
            var source = projects.SingleOrDefault(project => project.Id == fromProjectId);

            if (target is null || source is null || source == target || !item.Projects.Contains(source)) return;

            item.Projects.Remove(source);
            if (!target.IsInbox && !item.Projects.Contains(target)) item.Projects.Add(target);
        }, token);

    /// <summary>
    /// Puts a label on an item or takes it off. Only a label of one of the item's own projects goes on,
    /// and only in a project the user may change.
    /// </summary>
    public async Task SetLabelAsync(int itemId, int labelId, bool isOn, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await FindEditableAsync(context, itemId, userId, token);

        if (item is null) return;

        var projectIds = EditableProjectIds(item, userId);

        if (!isOn)
        {
            item.Labels.RemoveAll(label => label.Id == labelId && projectIds.Contains(label.ProjectId));
        }
        else if (item.Labels.All(label => label.Id != labelId))
        {
            var label = await context.Labels.SingleOrDefaultAsync(label => label.Id == labelId && projectIds.Contains(label.ProjectId), token);

            if (label is null) return;

            item.Labels.Add(label);
        }

        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Items);
    }

    /// <summary>
    /// Puts the label of a name on an item, as a label dragged from the sidebar asks: the sidebar lists names,
    /// and a label belongs to one project. With a project, which must be one of the item's, that project's label
    /// goes on; without one, the label of every project of the item that has one of that name. Where none has,
    /// the label is made, with the given colour, in the project or else in the first of the item's projects.
    /// </summary>
    public async Task AddLabelByNameAsync(int itemId, string labelName, Colour colour, int? projectId = null, CancellationToken token = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(labelName);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await FindEditableAsync(context, itemId, userId, token);

        if (item is null) return;

        var projectIds = EditableProjectIds(item, userId).FindAll(id => projectId is null || id == projectId);

        if (projectIds.Count == 0) return;

        // Compared by the database, so a name it holds equal to the dragged one is that label.
        var labels = await context.Labels.Where(label => projectIds.Contains(label.ProjectId) && label.Name == labelName).ToListAsync(token);

        if (labels.Count == 0)
        {
            labels.Add(new Label { ProjectId = projectIds[0], Name = labelName.Trim(), Colour = colour });
        }

        var newLabels = labels.Where(label => label.Id == 0 || item.Labels.All(itemLabel => itemLabel.Id != label.Id)).ToList();

        if (newLabels.Count == 0) return;

        item.Labels.AddRange(newLabels);
        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Items);
    }

    // Every list has its open items first and the done ones below them, each group newest first.
    // The filter gets the items the user has access to, and the user's id for what it must check itself.
    private async Task<List<Item>> ListAsync(Func<IQueryable<Item>, int, IQueryable<Item>> filter, CancellationToken token)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await filter(context.Items.AsNoTracking().VisibleTo(userId), userId)
            .WithProjectsAndLabelsFor(userId)
            .OrderBy(item => item.IsDone)
            .ThenByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .ToListAsync(token);

        Access.SetRoles(items, userId);

        return items;
    }

    // The item's projects the user may change, lowest id first. The item must have been loaded with WithProjectsAndLabelsFor.
    private static List<int> EditableProjectIds(Item item, int userId)
    {
        Access.SetRoles(item.Projects, userId);

        return [.. item.Projects.Where(project => project.CanEdit).Select(project => project.Id).Order()];
    }

    // An item the user may change, with its projects and labels as the user sees them, or null.
    private static Task<Item?> FindEditableAsync(MortarDbContext context, int itemId, int userId, CancellationToken token) =>
        context.Items
            .EditableBy(userId)
            .WithProjectsAndLabelsFor(userId)
            .SingleOrDefaultAsync(item => item.Id == itemId, token);

    // An item that is gone, or that the user may not change, is left alone without an error: the list is simply out of date.
    private async Task ChangeAsync(IReadOnlyCollection<int> itemIds, Action<Item> change, CancellationToken token)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items.EditableBy(userId).Where(item => itemIds.Contains(item.Id)).ToListAsync(token);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var item in items)
        {
            change(item);
            item.UpdatedAt = now;
        }

        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Items);
    }

    // Changes which projects hold each item, then applies the inbox rule: an item in any other project is not
    // in the inbox, and an item in no project is. A label of a project the item has left comes off.
    // The change gets the projects it may work with: those of the item's owner that the user may change,
    // so an item never leaves its owner's projects. The inbox is the owner's, whoever makes the change, and
    // every project and label of the item is loaded, since the rule counts those the user does not see too.
    private async Task ChangeProjectsAsync(IReadOnlyCollection<int> itemIds, Action<Item, List<Project>> change, CancellationToken token)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items
            .EditableBy(userId)
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .AsSplitQuery()
            .Where(item => itemIds.Contains(item.Id))
            .ToListAsync(token);

        if (items.Count == 0) return;

        // In a shared project the items are its owner's, so the projects and the inbox are looked up per owner.
        var ownerIds = items.Select(item => item.OwnerId).Distinct().ToList();
        var projects = await context.Projects.EditableBy(userId).Where(project => ownerIds.Contains(project.OwnerId)).ToListAsync(token);
        var inboxes = await context.Projects.Where(project => project.IsInbox && ownerIds.Contains(project.OwnerId)).ToDictionaryAsync(project => project.OwnerId, token);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var item in items)
        {
            var inbox = inboxes[item.OwnerId];
            change(item, projects.FindAll(project => project.OwnerId == item.OwnerId));

            // The inbox rule.
            if (item.Projects.Any(project => !project.IsInbox))
            {
                item.Projects.Remove(inbox);
            }
            else if (item.Projects.Count == 0)
            {
                item.Projects.Add(inbox);
            }

            // A label belongs to one project and leaves the item with it.
            item.Labels.RemoveAll(label => item.Projects.All(project => project.Id != label.ProjectId));
            item.UpdatedAt = now;
        }

        await context.SaveChangesAsync(token);

        // The counts of the projects the items left and came to, and the inbox's, are not right any more.
        changes.Notify(DataChange.Items);
    }
}