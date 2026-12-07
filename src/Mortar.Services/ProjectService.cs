namespace Mortar.Services;

/// <summary>
/// Lists, creates, renames and deletes the signed-in user's projects. The inbox is a project too,
/// but it is never renamed or deleted here.
/// </summary>
public class ProjectService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, TimeProvider timeProvider)
{
    /// <summary>
    /// Raised after a project is created, renamed, coloured, moved or deleted, so a component that shows the projects can reload them.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Returns the user's projects by name, without the inbox.
    /// </summary>
    public async Task<List<Project>> GetProjectsAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Projects.AsNoTracking()
            .Where(project => project.OwnerId == userId && !project.IsInbox)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(token);
    }

    /// <summary>
    /// Returns one of the user's projects, or null when it is gone, somebody else's or the inbox.
    /// </summary>
    public async Task<Project?> GetAsync(int projectId, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Projects.AsNoTracking()
            .SingleOrDefaultAsync(project => project.Id == projectId && project.OwnerId == userId && !project.IsInbox, token);
    }

    /// <summary>
    /// Returns the projects with their items that are not archived: the inbox, then the others in the user's order.
    /// With a view, only the inbox and that view's projects; without one, every project.
    /// A project's open items come first and the done ones below them, each group newest first, with their labels.
    /// </summary>
    public async Task<List<Project>> GetBoardAsync(int? viewId = null, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Projects.AsNoTracking()
            .Where(project => project.OwnerId == userId)
            .Where(project => viewId == null || project.IsInbox || project.Views.Any(view => view.Id == viewId && view.OwnerId == userId))
            .Include(project => project.Items
                .Where(item => !item.IsArchived)
                .OrderBy(item => item.IsDone)
                .ThenByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id))
            .ThenInclude(item => item.Labels)
            .AsSplitQuery()
            .OrderByDescending(project => project.IsInbox)
            .ThenBy(project => project.Position)
            .ThenBy(project => project.Id)
            .ToListAsync(token);
    }

    /// <summary>
    /// Creates a project with the default labels, last in the user's order.
    /// </summary>
    public async Task<Project> CreateAsync(string name, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var lastPosition = await context.Projects
            .Where(project => project.OwnerId == userId && !project.IsInbox)
            .MaxAsync(project => (int?)project.Position, token) ?? 0;

        var project = new Project { OwnerId = userId, Name = trimmedName, Position = lastPosition + 1, CreatedAt = timeProvider.GetUtcNow().UtcDateTime };
        project.Labels.AddRange(DefaultLabels.Create());

        context.Projects.Add(project);
        await context.SaveChangesAsync(token);

        Changed?.Invoke();

        return project;
    }

    /// <summary>
    /// Renames a project. A project that is gone, somebody else's or the inbox is left alone.
    /// </summary>
    public async Task RenameAsync(int projectId, string name, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects
            .SingleOrDefaultAsync(project => project.Id == projectId && project.OwnerId == userId && !project.IsInbox, token);

        if (project is null) return;

        project.Name = trimmedName;
        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Gives a project its colour, or takes it away with <c>null</c>. A project that is gone, somebody else's
    /// or the inbox is left alone.
    /// </summary>
    public async Task SetColourAsync(int projectId, Colour? colour, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects
            .SingleOrDefaultAsync(project => project.Id == projectId && project.OwnerId == userId && !project.IsInbox, token);

        if (project is null) return;

        project.Colour = colour;
        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Moves a project to the place another one has in the user's order: the other one and those between the two
    /// each move one place towards where it came from. The inbox stays first, so it is neither moved nor a place
    /// to move to. A project that is gone or somebody else's changes nothing.
    /// </summary>
    public async Task MoveAsync(int projectId, int targetProjectId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects
            .Where(project => project.OwnerId == userId && !project.IsInbox)
            .OrderBy(project => project.Position)
            .ThenBy(project => project.Id)
            .ToListAsync(token);

        var from = projects.FindIndex(project => project.Id == projectId);
        var to = projects.FindIndex(project => project.Id == targetProjectId);

        if (from < 0 || to < 0 || from == to) return;

        var moved = projects[from];
        projects.RemoveAt(from);
        projects.Insert(to, moved);

        // Numbered again from 1, which also closes the gaps deleted projects left.
        for (var index = 0; index < projects.Count; index++)
        {
            projects[index].Position = index + 1;
        }

        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Deletes a project with its labels. Its items stay: one that belongs to no other project goes back to the inbox.
    /// A project that is gone, somebody else's or the inbox is left alone.
    /// </summary>
    public async Task DeleteAsync(int projectId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects
            .Include(project => project.Items)
            .ThenInclude(item => item.Projects)
            .SingleOrDefaultAsync(project => project.Id == projectId && project.OwnerId == userId && !project.IsInbox, token);

        if (project is null) return;

        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == userId && project.IsInbox, token);

        foreach (var item in project.Items.Where(item => item.Projects.Count == 1))
        {
            item.Projects.Add(inbox);
        }

        context.Projects.Remove(project);
        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    private static string TrimAndValidate(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var trimmedName = name.Trim();

        if (trimmedName.Length is 0 or > Project.NameMaxLength)
        {
            throw new ArgumentException($"A project name has between 1 and {Project.NameMaxLength} characters.", nameof(name));
        }

        return trimmedName;
    }
}