namespace Mortar.Services;

/// <summary>
/// Lists the labels of the projects the signed-in user has access to, the inbox included, and creates, renames,
/// recolours and deletes those of the projects the user owns or is an editor of.
/// Putting a label on an item is <see cref="ItemService.SetLabelAsync"/>.
/// </summary>
public class LabelService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser)
{
    /// <summary>
    /// Raised after a label is created, renamed, recoloured or deleted, so a component that shows labels can reload them.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Returns every label of the user's projects, each with its project, by name.
    /// </summary>
    public async Task<List<Label>> GetLabelsAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.Labels.AsNoTracking()
            .VisibleTo(userId)
            .Include(label => label.Project)
            .OrderBy(label => label.Name)
            .ThenBy(label => label.Id)
            .ToListAsync(token);
    }

    /// <summary>
    /// Returns the names of the user's labels, each once however many projects have a label of that name,
    /// with the colour those labels share, if they share one.
    /// </summary>
    public async Task<List<LabelName>> GetNamesAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        // Grouped by the database, so two names it holds equal are one row here, as they are on the label's page.
        var names = await context.Labels
            .VisibleTo(userId)
            .GroupBy(label => label.Name)
            .Select(group => new { Name = group.Key, First = group.Min(label => label.Colour), Last = group.Max(label => label.Colour) })
            .OrderBy(group => group.Name)
            .ToListAsync(token);

        return [.. names.Select(group => new LabelName(group.Name, group.First == group.Last ? group.First : null))];
    }

    /// <summary>
    /// Creates a label in a project the user owns or is an editor of, or in the inbox when no project is given.
    /// A project that already has a label of that name keeps it, and that one is returned.
    /// </summary>
    public async Task<Label> CreateAsync(int? projectId, string name, Colour colour, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);
        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects
            .EditableBy(userId)
            .SingleOrDefaultAsync(project => projectId == null ? project.IsInbox && project.OwnerId == userId : project.Id == projectId, token)
            ?? throw new InvalidOperationException("The project to add the label to is gone, or you may only look at it. Reload the page.");

        var existing = await context.Labels.SingleOrDefaultAsync(label => label.ProjectId == project.Id && label.Name == trimmedName, token);

        if (existing is not null) return existing;

        var label = new Label { ProjectId = project.Id, Name = trimmedName, Colour = colour };

        context.Labels.Add(label);
        await context.SaveChangesAsync(token);

        Changed?.Invoke();

        return label;
    }

    /// <summary>
    /// Renames a label and says whether the name was free: a project has one label of a name, so <c>false</c>
    /// means another label of the project has it and nothing changed. A label that is gone or somebody else's is left alone, and so is every label for a read-only user: both give <c>true</c>.
    /// </summary>
    public async Task<bool> RenameAsync(int labelId, string name, CancellationToken token = default)
    {
        var trimmedName = TrimAndValidate(name);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return true;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var label = await context.Labels.EditableBy(userId).SingleOrDefaultAsync(label => label.Id == labelId, token);

        if (label is null) return true;

        var isTaken = await context.Labels.AnyAsync(other => other.ProjectId == label.ProjectId && other.Id != labelId && other.Name == trimmedName, token);

        if (isTaken) return false;

        label.Name = trimmedName;
        await context.SaveChangesAsync(token);

        Changed?.Invoke();

        return true;
    }

    /// <summary>
    /// Gives a label another colour. A label that is gone or somebody else's is left alone.
    /// </summary>
    public async Task SetColourAsync(int labelId, Colour colour, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var label = await context.Labels.EditableBy(userId).SingleOrDefaultAsync(label => label.Id == labelId, token);

        if (label is null) return;

        label.Colour = colour;
        await context.SaveChangesAsync(token);

        Changed?.Invoke();
    }

    /// <summary>
    /// Deletes a label, which takes it off every item that carries it. The items stay.
    /// </summary>
    public async Task DeleteAsync(int labelId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await context.Labels.EditableBy(userId).Where(label => label.Id == labelId).ExecuteDeleteAsync(token);

        Changed?.Invoke();
    }

    private static string TrimAndValidate(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var trimmedName = name.Trim();

        if (trimmedName.Length is 0 or > Label.NameMaxLength)
        {
            throw new ArgumentException($"A label name has between 1 and {Label.NameMaxLength} characters.", nameof(name));
        }

        return trimmedName;
    }
}