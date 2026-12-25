namespace Mortar.Services;

/// <summary>
/// Lists the projects the signed-in user owns or is a member of, each with the user's <see cref="Project.Role"/>,
/// and creates, renames, colours and deletes the user's own. The inbox is a project too, but it is never renamed,
/// deleted or shared.
/// </summary>
public class ProjectService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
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
    /// Creates a project with the default labels. Its card goes where a new card goes: under the shortest column.
    /// </summary>
    public async Task<Project> CreateAsync(string name, CancellationToken token = default)
    {
        var trimmedName = RequiredText.Trim(name, Project.NameMaxLength, "project name");
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = new Project { OwnerId = userId, Name = trimmedName, CreatedAt = timeProvider.GetUtcNow().UtcDateTime };
        project.Labels.AddRange(DefaultLabels.Create());

        context.Projects.Add(project);
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Projects);

        return project;
    }

    /// <summary>
    /// Renames a project, which only its owner does. A project that is gone, somebody else's or the inbox is left alone.
    /// </summary>
    public async Task RenameAsync(int projectId, string name, CancellationToken token = default)
    {
        var trimmedName = RequiredText.Trim(name, Project.NameMaxLength, "project name");

        await ChangeOwnAsync(projectId, project => project.Name = trimmedName, token);
    }

    /// <summary>
    /// Gives a project its colour, or takes it away with <c>null</c>, which only its owner does. A project that
    /// is gone, somebody else's or the inbox is left alone.
    /// </summary>
    public Task SetColourAsync(int projectId, Colour? colour, CancellationToken token = default) =>
        ChangeOwnAsync(projectId, project => project.Colour = colour, token);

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
            .OwnedBy(userId)
            .SingleOrDefaultAsync(project => project.Id == projectId, token);

        if (project is null) return;

        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == userId && project.IsInbox, token);

        foreach (var item in project.Items.Where(item => item.Projects.Count == 1))
        {
            item.Projects.Add(inbox);
        }

        context.Projects.Remove(project);
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Projects);
    }

    // What only a project's owner changes. A project that is gone, somebody else's or the inbox is left alone
    // without an error: the page is simply out of date.
    private async Task ChangeOwnAsync(int projectId, Action<Project> change, CancellationToken token)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.OwnedBy(userId).SingleOrDefaultAsync(project => project.Id == projectId, token);

        if (project is null) return;

        change(project);
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Projects);
    }
}