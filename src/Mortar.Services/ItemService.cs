using System.Linq.Expressions;

namespace Mortar.Services;

/// <summary>
/// Captures, lists and changes the signed-in user's items. Every query filters on the owner.
/// </summary>
public class ItemService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, TimeProvider timeProvider)
{
    /// <summary>
    /// Adds an item with the given title to the user's inbox.
    /// </summary>
    public Task<Item> CaptureAsync(string title, CancellationToken token = default) =>
        CaptureAsync(title, project => project.IsInbox, token);

    /// <summary>
    /// Adds an item with the given title straight to one of the user's projects.
    /// </summary>
    public Task<Item> CaptureAsync(string title, int projectId, CancellationToken token = default) =>
        CaptureAsync(title, project => project.Id == projectId, token);

    private async Task<Item> CaptureAsync(string title, Expression<Func<Project, bool>> isTarget, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(title);

        var trimmedTitle = title.Trim();

        if (trimmedTitle.Length is 0 or > Item.TitleMaxLength)
        {
            throw new ArgumentException($"A title has between 1 and {Item.TitleMaxLength} characters.", nameof(title));
        }

        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.Where(project => project.OwnerId == userId).SingleOrDefaultAsync(isTarget, token)
            ?? throw new InvalidOperationException("The project to add the item to does not exist any more. Reload the page.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new Item { OwnerId = userId, Title = trimmedTitle, CreatedAt = now, UpdatedAt = now };
        item.Projects.Add(project);

        context.Items.Add(item);
        await context.SaveChangesAsync(token);

        return item;
    }

    /// <summary>
    /// Returns the items in the inbox that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetInboxAsync(CancellationToken token = default) =>
        ListAsync(items => items.Where(item => !item.IsArchived && item.Projects.Any(project => project.IsInbox)), token);

    /// <summary>
    /// Returns the items of one project that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetProjectItemsAsync(int projectId, CancellationToken token = default) =>
        ListAsync(items => items.Where(item => !item.IsArchived && item.Projects.Any(project => project.Id == projectId)), token);

    /// <summary>
    /// Returns the starred items of every project that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetStarredAsync(CancellationToken token = default) =>
        ListAsync(items => items.Where(item => item.IsStarred && !item.IsArchived), token);

    /// <summary>
    /// Returns the archived items of every project, newest first.
    /// </summary>
    public Task<List<Item>> GetArchiveAsync(CancellationToken token = default) =>
        ListAsync(items => items.Where(item => item.IsArchived), token);

    /// <summary>
    /// Returns the items that carry a label of the given name and are not archived, newest first.
    /// Labels belong to projects, so this gathers the items of every project that has a label of that name.
    /// </summary>
    public Task<List<Item>> GetByLabelAsync(string labelName, CancellationToken token = default) =>
        ListAsync(items => items.Where(item => !item.IsArchived && item.Labels.Any(label => label.Name == labelName)), token);

    public Task SetDoneAsync(int itemId, bool isDone, CancellationToken token = default) =>
        ChangeAsync(itemId, item => item.IsDone = isDone, token);

    public Task SetStarredAsync(int itemId, bool isStarred, CancellationToken token = default) =>
        ChangeAsync(itemId, item => item.IsStarred = isStarred, token);

    public Task SetArchivedAsync(int itemId, bool isArchived, CancellationToken token = default) =>
        ChangeAsync(itemId, item => item.IsArchived = isArchived, token);

    /// <summary>
    /// Adds an item to another of the user's projects, which takes it out of the inbox.
    /// </summary>
    public Task AddToProjectAsync(int itemId, int projectId, CancellationToken token = default) =>
        ChangeProjectsAsync(itemId, (item, projects) =>
        {
            var target = projects.SingleOrDefault(project => project.Id == projectId && !project.IsInbox);
            if (target is not null && !item.Projects.Contains(target)) item.Projects.Add(target);
        }, token);

    /// <summary>
    /// Takes an item out of a project. An item left with no project goes back to the inbox.
    /// </summary>
    public Task RemoveFromProjectAsync(int itemId, int projectId, CancellationToken token = default) =>
        ChangeProjectsAsync(itemId, (item, _) => item.Projects.RemoveAll(project => project.Id == projectId && !project.IsInbox), token);

    /// <summary>
    /// Moves an item from one project to another. Moving it to the inbox only takes it out of the first project:
    /// it shows in the inbox when no other project holds it.
    /// </summary>
    public Task MoveToProjectAsync(int itemId, int fromProjectId, int toProjectId, CancellationToken token = default) =>
        ChangeProjectsAsync(itemId, (item, projects) =>
        {
            var target = projects.SingleOrDefault(project => project.Id == toProjectId);
            if (target is null || fromProjectId == toProjectId || item.Projects.All(project => project.Id != fromProjectId)) return;

            item.Projects.RemoveAll(project => project.Id == fromProjectId);
            if (!target.IsInbox && !item.Projects.Contains(target)) item.Projects.Add(target);
        }, token);

    /// <summary>
    /// Puts a label on an item or takes it off. Only a label of one of the item's own projects goes on.
    /// </summary>
    public async Task SetLabelAsync(int itemId, int labelId, bool isOn, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await context.Items
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .SingleOrDefaultAsync(item => item.Id == itemId && item.OwnerId == userId, token);
        if (item is null) return;

        if (!isOn)
        {
            item.Labels.RemoveAll(label => label.Id == labelId);
        }
        else if (item.Labels.All(label => label.Id != labelId))
        {
            var projectIds = item.Projects.Select(project => project.Id).ToList();
            var label = await context.Labels.SingleOrDefaultAsync(label => label.Id == labelId && projectIds.Contains(label.ProjectId), token);
            if (label is null) return;

            item.Labels.Add(label);
        }

        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);
    }

    // Every list has its open items first and the done ones below them, each group newest first.
    private async Task<List<Item>> ListAsync(Func<IQueryable<Item>, IQueryable<Item>> filter, CancellationToken token)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var ownItems = context.Items.AsNoTracking()
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .AsSplitQuery()
            .Where(item => item.OwnerId == userId);

        return await filter(ownItems)
            .OrderBy(item => item.IsDone)
            .ThenByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .ToListAsync(token);
    }

    // An item that is gone, or is somebody else's, is left alone without an error: the list is simply out of date.
    private async Task ChangeAsync(int itemId, Action<Item> change, CancellationToken token)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await context.Items.SingleOrDefaultAsync(item => item.Id == itemId && item.OwnerId == userId, token);
        if (item is null) return;

        change(item);
        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);
    }

    // Changes which of the user's projects hold an item, then applies the inbox rule: an item in any other
    // project is not in the inbox, and an item in no project is. A label of a project the item has left comes off.
    private async Task ChangeProjectsAsync(int itemId, Action<Item, List<Project>> change, CancellationToken token)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await context.Items
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .SingleOrDefaultAsync(item => item.Id == itemId && item.OwnerId == userId, token);
        if (item is null) return;

        var projects = await context.Projects.Where(project => project.OwnerId == userId).ToListAsync(token);
        change(item, projects);

        var inbox = projects.Single(project => project.IsInbox);

        if (item.Projects.Any(project => !project.IsInbox))
        {
            item.Projects.Remove(inbox);
        }
        else if (item.Projects.Count == 0)
        {
            item.Projects.Add(inbox);
        }

        item.Labels.RemoveAll(label => item.Projects.All(project => project.Id != label.ProjectId));

        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);
    }
}