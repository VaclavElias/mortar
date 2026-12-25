namespace Mortar.Web.Components.Shared;

/// <summary>
/// The labels that can go on an item, grouped the way a menu or a dialog lists them.
/// </summary>
public static class LabelGroups
{
    /// <summary>
    /// Returns the labels of the projects the item is in, one group per project with its heading.
    /// A label belongs to a project, so an item in several projects has a group of labels for each.
    /// </summary>
    public static List<(int ProjectId, string Heading, List<Label> Labels)> Of(ItemSummary item, IEnumerable<Label> labels)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(labels);

        var projects = item.Projects.ToDictionary(project => project.Id);

        return labels
            .Where(label => projects.ContainsKey(label.ProjectId))
            .GroupBy(label => label.ProjectId)
            .Select(group => (group.Key, Heading(projects[group.Key]), group.ToList()))
            .ToList();
    }

    private static string Heading(ProjectSummary project) => project.IsInbox ? "Labels of the inbox" : $"Labels of {project.Name}";
}