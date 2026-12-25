namespace Mortar.Services;

/// <summary>
/// Lists the projects the signed-in user owns or is a member of, each with what the user is in it
/// (<see cref="ProjectSummary"/>), and creates, renames, colours and deletes the user's own. The inbox is a
/// project too, but it is never renamed, deleted or shared.
/// </summary>
public class ProjectService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    /// <summary>
    /// Returns the user's projects and those shared with the user, by name, without the inbox.
    /// </summary>
    public async Task<List<ProjectSummary>> GetProjectsAsync(CancellationToken token = default)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .Where(project => !project.IsInbox)
            .WithMembershipOf(userId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(token);

        return projects.ConvertAll(project => project.ToSummary(userId));
    }

    /// <summary>
    /// Returns a project the user owns or is a member of, or null when it is gone, not shared with the user or the inbox.
    /// </summary>
    public async Task<ProjectSummary?> GetAsync(int projectId, CancellationToken token = default)
    {
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .WithMembershipOf(userId)
            .SingleOrDefaultAsync(project => project.Id == projectId && !project.IsInbox, token);

        return project?.ToSummary(userId);
    }

    /// <summary>
    /// Creates a project with the default labels. Its card goes where a new card goes: under the shortest column.
    /// </summary>
    public async Task<ProjectSummary> CreateAsync(string name, CancellationToken token = default)
    {
        var trimmedName = RequiredText.Trim(name, Project.NameMaxLength, "project name");
        var userId = currentUser.GetIdForCreating();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = new Project { OwnerId = userId, Name = trimmedName, CreatedAt = timeProvider.GetUtcNow().UtcDateTime };
        project.Labels.AddRange(DefaultLabels.Create());

        context.Projects.Add(project);
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Projects);

        return project.ToSummary(userId);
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
    /// belongs to no other project goes back to the inbox (<see cref="ItemPlaces.MoveOutAsync"/>). A project that
    /// is gone, somebody else's or the inbox is left alone.
    /// </summary>
    public async Task DeleteAsync(int projectId, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        // Read locked, as whoever adds an item to the project reads it: the two wait for each other, so no item
        // comes to the project between the look at its items and its deletion.
        var project = await context.LockedProject(projectId).OwnedBy(userId).SingleOrDefaultAsync(token);

        if (project is null) return;

        await ItemPlaces.MoveOutAsync(context, project, timeProvider.GetUtcNow().UtcDateTime, token);

        context.Projects.Remove(project);
        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        changes.Notify(DataChange.Projects);
    }

    // What only a project's owner changes. A project that is gone, somebody else's or the inbox is left alone
    // without an error: the page is simply out of date.
    private async Task ChangeOwnAsync(int projectId, Action<Project> change, CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.OwnedBy(userId).SingleOrDefaultAsync(project => project.Id == projectId, token);

        if (project is null) return;

        change(project);
        await context.SaveChangesAsync(token);

        changes.Notify(DataChange.Projects);
    }
}