using System.Linq.Expressions;

namespace Mortar.Services;

/// <summary>
/// Captures, lists and changes the signed-in user's items. Every query filters on the owner.
/// </summary>
public class ItemService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, TimeProvider timeProvider)
{
    private const int MaxSearchWords = 8;
    private const string LikeEscape = "\\";

    /// <summary>
    /// Raised after an item is captured, so a component that lists items or counts them can load them again.
    /// A change to an item that exists does not raise it: whoever makes one reloads what it shows.
    /// </summary>
    public event Action? Captured;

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
        var trimmedTitle = TrimTitle(title);
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.Where(project => project.OwnerId == userId).SingleOrDefaultAsync(isTarget, token)
            ?? throw new InvalidOperationException("The project to add the item to does not exist any more. Reload the page.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new Item { OwnerId = userId, Title = trimmedTitle, CreatedAt = now, UpdatedAt = now };
        item.Projects.Add(project);

        context.Items.Add(item);
        await context.SaveChangesAsync(token);

        Captured?.Invoke();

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

    /// <summary>
    /// Returns the items whose title or body holds every word of the text, the archived ones too, newest first.
    /// A text with no word finds nothing. Capitals count as the database's collation says.
    /// </summary>
    public Task<List<Item>> GetMatchingAsync(string? text, CancellationToken token = default)
    {
        var patterns = ToLikePatterns(text);

        if (patterns.Count == 0) return Task.FromResult(new List<Item>());

        return ListAsync(items => patterns.Aggregate(items, (matching, pattern) =>
            matching.Where(item => EF.Functions.Like(item.Title, pattern, LikeEscape) || EF.Functions.Like(item.Body, pattern, LikeEscape))), token);
    }

    /// <summary>
    /// Counts the user's open items, those neither done nor archived, for the sidebar: in the inbox, starred,
    /// in each project and under each label name.
    /// </summary>
    public async Task<OpenCounts> GetOpenCountsAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects
            .Where(project => project.OwnerId == userId)
            .Select(project => new { project.Id, project.IsInbox, Count = project.Items.Count(item => !item.IsDone && !item.IsArchived) })
            .ToListAsync(token);

        var starred = await context.Items.CountAsync(item => item.OwnerId == userId && item.IsStarred && !item.IsDone && !item.IsArchived, token);

        // An item that carries a label of one name from two projects counts once, as the label's page lists it once.
        var labels = await context.Labels
            .Where(label => label.Project!.OwnerId == userId)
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
            projects.Where(project => !project.IsInbox).ToDictionary(project => project.Id, project => project.Count),
            byLabelName);
    }

    /// <summary>
    /// Returns one of the user's items with its projects and labels, or null when it is gone or somebody else's.
    /// </summary>
    public async Task<Item?> GetAsync(int itemId, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Items.AsNoTracking()
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .AsSplitQuery()
            .SingleOrDefaultAsync(item => item.Id == itemId && item.OwnerId == userId, token);
    }

    /// <summary>
    /// Changes an item's title and its body, which is Markdown. The title is trimmed and must not be empty.
    /// </summary>
    public async Task UpdateAsync(int itemId, string title, string body, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(body);

        var trimmedTitle = TrimTitle(title);

        if (body.Length > Item.BodyMaxLength)
        {
            throw new ArgumentException($"A body has at most {Item.BodyMaxLength} characters.", nameof(body));
        }

        await ChangeAsync([itemId], item =>
        {
            item.Title = trimmedTitle;
            item.Body = body;
        }, token);
    }

    public Task SetDoneAsync(int itemId, bool isDone, CancellationToken token = default) =>
        SetDoneAsync([itemId], isDone, token);

    /// <summary>
    /// Marks several items done, or not done, at once.
    /// </summary>
    public Task SetDoneAsync(IReadOnlyCollection<int> itemIds, bool isDone, CancellationToken token = default) =>
        ChangeAsync(itemIds, item => item.IsDone = isDone, token);

    public Task SetStarredAsync(int itemId, bool isStarred, CancellationToken token = default) =>
        ChangeAsync([itemId], item => item.IsStarred = isStarred, token);

    public Task SetArchivedAsync(int itemId, bool isArchived, CancellationToken token = default) =>
        SetArchivedAsync([itemId], isArchived, token);

    /// <summary>
    /// Archives several items, or moves them out of the archive, at once.
    /// </summary>
    public Task SetArchivedAsync(IReadOnlyCollection<int> itemIds, bool isArchived, CancellationToken token = default) =>
        ChangeAsync(itemIds, item => item.IsArchived = isArchived, token);

    /// <summary>
    /// Adds an item to another of the user's projects, which takes it out of the inbox.
    /// </summary>
    public Task AddToProjectAsync(int itemId, int projectId, CancellationToken token = default) =>
        AddToProjectAsync([itemId], projectId, token);

    /// <summary>
    /// Adds several items to another of the user's projects at once.
    /// </summary>
    public Task AddToProjectAsync(IReadOnlyCollection<int> itemIds, int projectId, CancellationToken token = default) =>
        ChangeProjectsAsync(itemIds, (item, projects) =>
        {
            var target = projects.SingleOrDefault(project => project.Id == projectId && !project.IsInbox);
            if (target is not null && !item.Projects.Contains(target)) item.Projects.Add(target);
        }, token);

    /// <summary>
    /// Takes an item out of a project. An item left with no project goes back to the inbox.
    /// </summary>
    public Task RemoveFromProjectAsync(int itemId, int projectId, CancellationToken token = default) =>
        ChangeProjectsAsync([itemId], (item, _) => item.Projects.RemoveAll(project => project.Id == projectId && !project.IsInbox), token);

    /// <summary>
    /// Moves an item from one project to another. Moving it to the inbox only takes it out of the first project:
    /// it shows in the inbox when no other project holds it.
    /// </summary>
    public Task MoveToProjectAsync(int itemId, int fromProjectId, int toProjectId, CancellationToken token = default) =>
        ChangeProjectsAsync([itemId], (item, projects) =>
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
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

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
            var projectIds = item.Projects.ConvertAll(project => project.Id);
            var label = await context.Labels.SingleOrDefaultAsync(label => label.Id == labelId && projectIds.Contains(label.ProjectId), token);

            if (label is null) return;

            item.Labels.Add(label);
        }

        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);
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

        var item = await context.Items
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .AsSplitQuery()
            .SingleOrDefaultAsync(item => item.Id == itemId && item.OwnerId == userId, token);

        if (item is null) return;

        var projectIds = item.Projects.Select(project => project.Id).Where(id => projectId is null || id == projectId).Order().ToList();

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

    // A word is looked for as it is written: what LIKE reads as a wildcard is escaped.
    private static List<string> ToLikePatterns(string? text) =>
        (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxSearchWords)
            .Select(word => $"%{word.Replace(LikeEscape, LikeEscape + LikeEscape).Replace("%", LikeEscape + "%").Replace("_", LikeEscape + "_").Replace("[", LikeEscape + "[")}%")
            .ToList();

    private static string TrimTitle(string title)
    {
        ArgumentNullException.ThrowIfNull(title);

        var trimmedTitle = title.Trim();

        if (trimmedTitle.Length is 0 or > Item.TitleMaxLength)
        {
            throw new ArgumentException($"A title has between 1 and {Item.TitleMaxLength} characters.", nameof(title));
        }

        return trimmedTitle;
    }

    // An item that is gone, or is somebody else's, is left alone without an error: the list is simply out of date.
    private async Task ChangeAsync(IReadOnlyCollection<int> itemIds, Action<Item> change, CancellationToken token)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items.Where(item => itemIds.Contains(item.Id) && item.OwnerId == userId).ToListAsync(token);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var item in items)
        {
            change(item);
            item.UpdatedAt = now;
        }

        await context.SaveChangesAsync(token);
    }

    // Changes which of the user's projects hold each item, then applies the inbox rule: an item in any other
    // project is not in the inbox, and an item in no project is. A label of a project the item has left comes off.
    private async Task ChangeProjectsAsync(IReadOnlyCollection<int> itemIds, Action<Item, List<Project>> change, CancellationToken token)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var items = await context.Items
            .Include(item => item.Projects)
            .Include(item => item.Labels)
            .AsSplitQuery()
            .Where(item => itemIds.Contains(item.Id) && item.OwnerId == userId)
            .ToListAsync(token);

        if (items.Count == 0) return;

        var projects = await context.Projects.Where(project => project.OwnerId == userId).ToListAsync(token);
        var inbox = projects.Single(project => project.IsInbox);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var item in items)
        {
            change(item, projects);

            if (item.Projects.Any(project => !project.IsInbox))
            {
                item.Projects.Remove(inbox);
            }
            else if (item.Projects.Count == 0)
            {
                item.Projects.Add(inbox);
            }

            item.Labels.RemoveAll(label => item.Projects.All(project => project.Id != label.ProjectId));
            item.UpdatedAt = now;
        }

        await context.SaveChangesAsync(token);
    }
}