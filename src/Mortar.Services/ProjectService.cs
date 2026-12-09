namespace Mortar.Services;

/// <summary>
/// Lists the projects the signed-in user owns or is a member of, each with the user's <see cref="Project.Role"/>,
/// and creates, renames and deletes the user's own. The inbox is a project too, but it is never renamed,
/// deleted or shared.
/// </summary>
public class ProjectService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, TimeProvider timeProvider)
{
    /// <summary>
    /// Raised after a project is created, renamed, coloured, moved or deleted, so a component that shows the projects can reload them.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Returns the user's projects and those shared with the user, by name, without the inbox.
    /// </summary>
    public async Task<List<Project>> GetProjectsAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .Where(project => !project.IsInbox)
            .WithMembershipOf(userId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(token);

        Access.SetRoles(projects, userId);

        return projects;
    }

    /// <summary>
    /// Returns a project the user owns or is a member of, or null when it is gone, not shared with the user or the inbox.
    /// </summary>
    public async Task<Project?> GetAsync(int projectId, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .WithMembershipOf(userId)
            .SingleOrDefaultAsync(project => project.Id == projectId && !project.IsInbox, token);

        if (project is not null) Access.SetRoles([project], userId);

        return project;
    }

    /// <summary>
    /// Returns the projects with their items that are not archived: the inbox, then the others, the user's own
    /// and those shared with the user, in the user's order. With a view, only the inbox and that view's projects;
    /// without one, every project. A project's open items come first and the done ones below them, each group
    /// newest first, with the labels the user has access to.
    /// </summary>
    public async Task<List<Project>> GetBoardAsync(int? viewId = null, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .Where(project => viewId == null || project.IsInbox || project.Views.Any(view => view.Id == viewId && view.OwnerId == userId))
            .WithMembershipOf(userId)
            .Include(project => project.Items
                .Where(item => !item.IsArchived)
                .OrderBy(item => item.IsDone)
                .ThenByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id))
            .ThenInclude(item => item.Labels.Where(label => label.Project!.OwnerId == userId || label.Project.Members.Any(member => member.UserId == userId)))
            .AsSplitQuery()
            .ToListAsync(token);

        Access.SetRoles(projects, userId);

        // A shared project's place is the member's own, so the order is made here and not by the database.
        return [.. projects
            .OrderByDescending(project => project.IsInbox)
            .ThenBy(project => Access.PositionFor(project, userId))
            .ThenBy(project => project.Id)];
    }

    /// <summary>
    /// Creates a project with the default labels, last in the user's order.
    /// </summary>
    public async Task<Project> CreateAsync(string name, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var lastOwn = await context.Projects
            .Where(project => project.OwnerId == userId && !project.IsInbox)
            .MaxAsync(project => (int?)project.Position, token) ?? 0;

        var lastShared = await context.ProjectMembers
            .Where(member => member.UserId == userId)
            .MaxAsync(member => (int?)member.Position, token) ?? 0;

        var project = new Project { OwnerId = userId, Name = trimmedName, Position = Math.Max(lastOwn, lastShared) + 1, CreatedAt = timeProvider.GetUtcNow().UtcDateTime };
        project.Labels.AddRange(DefaultLabels.Create());

        context.Projects.Add(project);
        await context.SaveChangesAsync(token);

        Changed?.Invoke();

        return project;
    }

    /// <summary>
    /// Renames a project, which only its owner does. A project that is gone, somebody else's or the inbox is left alone.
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
    /// Gives a project its colour, or takes it away with <c>null</c>, which only its owner does. A project that
    /// is gone, somebody else's or the inbox is left alone.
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
    /// to move to. A project that is gone or not the user's to see changes nothing. The order is the user's own:
    /// a project shared with the user moves among the user's cards and stays where it is for everybody else.
    /// </summary>
    public async Task MoveAsync(int projectId, int targetProjectId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var visible = await context.Projects
            .VisibleTo(userId)
            .Where(project => !project.IsInbox)
            .WithMembershipOf(userId)
            .ToListAsync(token);

        var projects = visible.OrderBy(project => Access.PositionFor(project, userId)).ThenBy(project => project.Id).ToList();
        var from = projects.FindIndex(project => project.Id == projectId);
        var to = projects.FindIndex(project => project.Id == targetProjectId);

        if (from < 0 || to < 0 || from == to) return;

        var moved = projects[from];
        projects.RemoveAt(from);
        projects.Insert(to, moved);

        // Numbered again from 1, which also closes the gaps deleted projects left.
        for (var index = 0; index < projects.Count; index++)
        {
            Access.SetPosition(projects[index], userId, index + 1);
        }

        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Deletes a project with its labels and its members, which only its owner does. Its items stay: one that
    /// belongs to no other project goes back to the inbox. A project that is gone, somebody else's or the inbox is left alone.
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