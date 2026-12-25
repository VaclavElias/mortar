namespace Mortar.Services;

/// <summary>
/// How many open items, those neither done nor archived, each row of the sidebar holds, and how many
/// items are in the archive.
/// </summary>
/// <param name="Inbox">The open items in the inbox.</param>
/// <param name="Starred">The open items with a star, in whatever project.</param>
/// <param name="Archived">The items in the archive, done or not: what was put away, the one count that is not of open items.</param>
/// <param name="ByProject">The open items of each project, by its id; a project with none may be missing.</param>
/// <param name="ByLabelName">The open items under each label name, whatever the capitals; a name with none is missing.</param>
public record OpenCounts(int Inbox, int Starred, int Archived, IReadOnlyDictionary<int, int> ByProject, IReadOnlyDictionary<string, int> ByLabelName)
{
    /// <summary>
    /// The counts before they are loaded: nothing anywhere.
    /// </summary>
    public static OpenCounts None { get; } = new(0, 0, 0, new Dictionary<int, int>(), new Dictionary<string, int>());

    public int OfProject(int projectId) => ByProject.GetValueOrDefault(projectId);

    public int OfLabel(string labelName) => ByLabelName.GetValueOrDefault(labelName);

    /// <summary>
    /// Counts what a user sees: the open items in the inbox, starred, in each project and under each label name,
    /// and everything in the archive.
    /// </summary>
    internal static async Task<OpenCounts> CountAsync(MortarDbContext context, int userId, CancellationToken token)
    {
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
}