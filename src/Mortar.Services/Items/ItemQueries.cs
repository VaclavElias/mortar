namespace Mortar.Services;

/// <summary>
/// Reads items for the signed-in user: the lists of the pages, an item for its dialog and the counts of the
/// sidebar. Every query starts from <see cref="Access"/>, and what comes back is a read model that says the
/// user's own star and rights outright (<see cref="ItemSummary"/>, <see cref="ItemDetails"/>). A list has the
/// open items first and the done ones below, each group newest first; the archive has the last archived first.
/// A list, a count and a search are of items of their own: a subtask comes with its parent and nowhere else.
/// It changes nothing.
/// </summary>
public class ItemQueries(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser)
{
    // A control that offers items to choose from shows no more than this many.
    private const int MaxPossibleParents = 200;

    /// <summary>
    /// Returns the items in the inbox that are not archived, the open ones first.
    /// </summary>
    public Task<List<ItemSummary>> GetInboxAsync(CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => item.ArchivedAt == null).InInboxOf(userId), token);

    /// <summary>
    /// Returns the items of one project that are not archived, the open ones first.
    /// </summary>
    public Task<List<ItemSummary>> GetProjectItemsAsync(int projectId, CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => item.ArchivedAt == null).InProject(projectId, userId), token);

    /// <summary>
    /// Returns the items of every project that the user starred and that are not archived, the open ones first.
    /// </summary>
    public Task<List<ItemSummary>> GetStarredAsync(CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => item.ArchivedAt == null).StarredBy(userId), token);

    /// <summary>
    /// Returns the archived items of every project, the last archived first, done or not.
    /// </summary>
    public Task<List<ItemSummary>> GetArchiveAsync(CancellationToken token = default) =>
        ListAsync((items, _) => items.Where(item => item.ArchivedAt != null), token, LastArchivedFirst);

    /// <summary>
    /// Returns the items that carry a label of the given name and are not archived, the open ones first.
    /// Labels belong to projects, so this gathers the items of every project that has a label of that name.
    /// </summary>
    public Task<List<ItemSummary>> GetByLabelAsync(string labelName, CancellationToken token = default) =>
        ListAsync((items, userId) => items.Where(item => item.ArchivedAt == null).WithLabelNamed(labelName, userId), token);

    /// <summary>
    /// Returns the items whose title or body holds every word of the text and that pass each of its filters
    /// (<see cref="SearchQuery"/>), the open ones first. Words alone find the archived items too; a filter that stands for
    /// a page finds what that page shows. An empty text finds nothing. Capitals count as the database's collation says.
    /// </summary>
    public Task<List<ItemSummary>> GetMatchingAsync(string? text, CancellationToken token = default)
    {
        var query = SearchQuery.Of(text);

        return query.IsEmpty ? Task.FromResult(new List<ItemSummary>()) : ListAsync((items, userId) => Matching(query, items, userId), token);
    }

    /// <summary>
    /// Returns an item for its dialog, with its projects and labels, those the user has access to, or null when
    /// it is gone or the user has no access to it.
    /// </summary>
    public async Task<ItemDetails?> GetAsync(int itemId, CancellationToken token = default)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var item = await context.Items.AsNoTracking()
            .VisibleTo(userId)
            .WithPlacesFor(userId)
            .Include(item => item.CreatedBy)
            .SingleOrDefaultAsync(item => item.Id == itemId, token);

        if (item is null) return null;

        var summary = item.ToSummary(userId);

        // Who added the item is said where it can be somebody else: on an item a member added, and on every item
        // of a project that is shared with the user. An item of the user's own that the user added says only when.
        var canBeSomebodyElse = item.CreatedById != item.OwnerId || summary.Projects.Any(project => project.Role != ProjectRole.Owner);

        return new ItemDetails(summary)
        {
            UpdatedAt = item.UpdatedAt,
            DoneAt = item.DoneAt,
            AddedBy = canBeSomebodyElse ? item.CreatedBy?.DisplayName : null
        };
    }

    /// <summary>
    /// The items the given one can be made a subtask of, newest first: the open items of its owner that the user
    /// may change and that share a project with it. None for an item that is a subtask already, or that the user
    /// may not change. Whether the item itself can be one is the move's to say (<see cref="SubtaskService.MoveUnderAsync"/>).
    /// </summary>
    public async Task<List<ItemTitle>> GetPossibleParentsAsync(int itemId, CancellationToken token = default)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Items.AsNoTracking()
            .EditableBy(userId)
            .OfTheirOwn()
            .Where(other => other.Id != itemId && other.DoneAt == null && other.ArchivedAt == null)
            .Where(other => context.Items.EditableBy(userId).Any(item => item.Id == itemId && item.ParentId == null && item.OwnerId == other.OwnerId
                && item.Placements.Any(placement => other.Placements.Any(shared => shared.ProjectId == placement.ProjectId))))
            .OrderByDescending(other => other.CreatedAt)
            .ThenByDescending(other => other.Id)
            .Take(MaxPossibleParents)
            .Select(other => new ItemTitle(other.Id, other.Title))
            .ToListAsync(token);
    }

    /// <summary>
    /// Counts the user's open items, those neither done nor archived, for the sidebar: in the inbox, starred,
    /// in each project and under each label name. The archive's count is of everything in it.
    /// </summary>
    public async Task<OpenCounts> GetOpenCountsAsync(CancellationToken token = default)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects
            .VisibleTo(userId)
            .Select(project => new { project.Id, project.IsInbox, Count = project.Placements.Count(placement => placement.Item!.DoneAt == null && placement.Item.ArchivedAt == null) })
            .ToListAsync(token);

        var starred = await context.Items.VisibleTo(userId).OfTheirOwn().StarredBy(userId).CountAsync(item => item.DoneAt == null && item.ArchivedAt == null, token);
        var archived = await context.Items.VisibleTo(userId).OfTheirOwn().CountAsync(item => item.ArchivedAt != null, token);

        // An item that carries a label of one name from two projects counts once, as the label's page lists it once.
        var labels = await context.Labels
            .VisibleTo(userId)
            .SelectMany(label => label.Uses.Where(use => use.Placement!.Item!.DoneAt == null && use.Placement.Item.ArchivedAt == null), (label, use) => new { label.Name, use.ItemId })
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

    // The filter gets the items the user has access to, and the user's id for what it must check itself. A list
    // has its open items first, unless it is given an order of its own.
    private async Task<List<ItemSummary>> ListAsync(
        Func<IQueryable<Item>, int, IQueryable<Item>> filter,
        CancellationToken token,
        Func<IQueryable<Item>, IQueryable<Item>>? order = null)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var listed = filter(context.Items.AsNoTracking().VisibleTo(userId).OfTheirOwn(), userId).WithPlacesFor(userId);
        var items = await (order ?? OpenFirst)(listed).ToListAsync(token);

        return items.ConvertAll(item => item.ToSummary(userId));
    }

    // The order of every list but the archive: the open items first and the done ones below them, each group newest first.
    private static IQueryable<Item> OpenFirst(IQueryable<Item> items) =>
        items.OrderBy(item => item.DoneAt != null).ThenByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id);

    // The archive's order: what was put away last comes first, and of two put away together the newer item.
    private static IQueryable<Item> LastArchivedFirst(IQueryable<Item> items) =>
        items.OrderByDescending(item => item.ArchivedAt).ThenByDescending(item => item.Id);

    // Leaves the items a search asks for: SearchQuery reads the text and knows nothing of the database, and this
    // is the half that does. It says nothing of access to an item itself, so it is given the items the user may see.
    private static IQueryable<Item> Matching(SearchQuery query, IQueryable<Item> items, int userId)
    {
        foreach (var pattern in query.Patterns)
        {
            // A word in a subtask's title finds its item, which shows the subtask under it.
            items = items.Where(item => EF.Functions.Like(item.Title, pattern, SearchPattern.Escape)
                || EF.Functions.Like(item.Body, pattern, SearchPattern.Escape)
                || item.Subtasks.Any(subtask => EF.Functions.Like(subtask.Title, pattern, SearchPattern.Escape)));
        }

        foreach (var label in query.Labels)
        {
            items = items.WithLabelWritten(label, userId);
        }

        foreach (var project in query.Projects)
        {
            items = items.InProjectWritten(project, userId);
        }

        if (query.IsStarred) items = items.StarredBy(userId);
        if (query.IsInInbox) items = items.InInboxOf(userId);

        var isInArchive = query.IsInArchive;

        return isInArchive || query.IsOfPage ? items.Where(item => item.ArchivedAt.HasValue == isInArchive) : items;
    }
}