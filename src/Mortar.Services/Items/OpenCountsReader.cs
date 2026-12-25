namespace Mortar.Services;

/// <summary>
/// Counts what the sidebar shows beside its rows (<see cref="OpenCounts"/>).
/// </summary>
internal static class OpenCountsReader
{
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