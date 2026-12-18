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
}