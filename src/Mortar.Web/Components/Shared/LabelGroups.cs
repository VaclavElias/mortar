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
    public static List<(int ProjectId, string Heading, List<Label> Labels)> Of(Item item, IEnumerable<Label> labels)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(labels);

        return labels
            .Where(label => item.Projects.Any(project => project.Id == label.ProjectId))
            .GroupBy(label => label.ProjectId)
            .Select(group => (group.Key, Heading(group.First().Project), group.ToList()))
            .ToList();
    }

    private static string Heading(Project? project) => project is { IsInbox: false } ? $"Labels of {project.Name}" : "Labels of the inbox";
}