namespace Mortar.Services;

/// <summary>
/// Lists, creates, renames and deletes the signed-in user's views, and says which projects each one shows.
/// </summary>
public class ViewService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser)
{
    /// <summary>
    /// Raised after a view is created, renamed or deleted, or a project is put in one or taken out,
    /// so a component that shows the views can reload them.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Returns the user's views with their projects, in the order they were created.
    /// </summary>
    public async Task<List<View>> GetViewsAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Views.AsNoTracking()
            .Include(view => view.Projects)
            .Where(view => view.OwnerId == userId)
            .OrderBy(view => view.Id)
            .ToListAsync(token);
    }

    /// <summary>
    /// Creates a view with no projects in it.
    /// </summary>
    public async Task<View> CreateAsync(string name, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var view = new View { OwnerId = userId, Name = trimmedName };

        context.Views.Add(view);
        await context.SaveChangesAsync(token);

        Changed?.Invoke();

        return view;
    }

    /// <summary>
    /// Renames a view. A view that is gone or somebody else's is left alone.
    /// </summary>
    public async Task RenameAsync(int viewId, string name, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var view = await context.Views.SingleOrDefaultAsync(view => view.Id == viewId && view.OwnerId == userId, token);

        if (view is null) return;

        view.Name = trimmedName;
        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Deletes a view. Its projects and their items are not touched.
    /// </summary>
    public async Task DeleteAsync(int viewId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await context.Views.Where(view => view.Id == viewId && view.OwnerId == userId).ExecuteDeleteAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Puts a project the user owns or is a member of in a view, or takes it out. The inbox is in every view and is never put in one.
    /// </summary>
    public async Task SetProjectAsync(int viewId, int projectId, bool isIn, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var view = await context.Views.Include(view => view.Projects).SingleOrDefaultAsync(view => view.Id == viewId && view.OwnerId == userId, token);

        if (view is null) return;

        if (!isIn)
        {
            view.Projects.RemoveAll(project => project.Id == projectId);
        }
        else if (view.Projects.All(project => project.Id != projectId))
        {
            var project = await context.Projects
                .VisibleTo(userId)
                .SingleOrDefaultAsync(project => project.Id == projectId && !project.IsInbox, token);

            if (project is null) return;

            view.Projects.Add(project);
        }

        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    private static string TrimAndValidate(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var trimmedName = name.Trim();

        if (trimmedName.Length is 0 or > View.NameMaxLength)
        {
            throw new ArgumentException($"A view name has between 1 and {View.NameMaxLength} characters.", nameof(name));
        }

        return trimmedName;
    }
}