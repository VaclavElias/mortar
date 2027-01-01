namespace Mortar.Core;

/// <summary>
/// What the text of a search asks for: words, and filters such as <c>label:to-do</c>, <c>project:the-cabin</c>,
/// <c>in:inbox</c>, <c>in:archive</c> and <c>is:starred</c>. A name in a filter is written as Gmail writes one,
/// in small letters and with a dash for a space. This is the one place that writes a filter and reads it back:
/// a new filter goes here, and in the hint of the search page.
/// </summary>
public sealed class SearchQuery
{
    private const string LabelFilter = "label";
    private const string ProjectFilter = "project";

    private readonly List<string> _labels = [];
    private readonly List<string> _projects = [];

    private SearchQuery()
    {
    }

    /// <summary>
    /// The filter that finds the starred items.
    /// </summary>
    public static string Starred => "is:starred";

    /// <summary>
    /// The filter that finds the archived items.
    /// </summary>
    public static string Archive => "in:archive";

    /// <summary>
    /// The patterns of the words, which an item's title or body must match.
    /// </summary>
    internal IReadOnlyList<string> Patterns { get; private set; } = [];

    /// <summary>
    /// Whether a word of the search is in one of the item's subtasks, so that the item a search found is shown
    /// with them: the word may be in no other place of it. The filters are no words.
    /// </summary>
    public static bool FindsSubtaskOf(string? text, ItemSummary item)
    {
        var words = (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(part => !new SearchQuery().TakeFilter(part)).Take(SearchPattern.MaxWords).ToList();

        return item.Subtasks.Any(subtask => words.Exists(word => subtask.Title.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// The names of the labels an item must carry, as they are written in a filter.
    /// </summary>
    internal IReadOnlyList<string> Labels => _labels;

    /// <summary>
    /// The names of the projects an item must be in, as they are written in a filter.
    /// </summary>
    internal IReadOnlyList<string> Projects => _projects;

    internal bool IsStarred { get; private set; }

    internal bool IsInInbox { get; private set; }

    internal bool IsInArchive { get; private set; }

    /// <summary>
    /// Says whether a filter stands for a page of the sidebar. Such a page leaves the archived items out,
    /// and so does a search that narrows it, while words alone look in the archive too.
    /// </summary>
    internal bool IsOfPage => IsStarred || IsInInbox || _labels.Count > 0 || _projects.Count > 0;

    internal bool IsEmpty => Patterns.Count == 0 && !IsOfPage && !IsInArchive;

    /// <summary>
    /// The filter that finds the items with a label of this name.
    /// </summary>
    public static string ForLabel(string name) => $"{LabelFilter}:{Written(name)}";

    /// <summary>
    /// The filter that finds the items of a project of this name.
    /// </summary>
    public static string ForProject(string name) => $"{ProjectFilter}:{Written(name)}";

    /// <summary>
    /// Reads the text of a search. What looks like a filter and is none, an address for one, is a word.
    /// </summary>
    internal static SearchQuery Of(string? text)
    {
        var query = new SearchQuery();
        var words = (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(part => !query.TakeFilter(part)).ToList();

        query.Patterns = SearchPattern.Of(string.Join(' ', words));

        return query;
    }

    // Only a space becomes a dash: the query compares a stored name with its spaces replaced the same way.
    private static string Written(string name) => name.Replace(' ', '-').ToLowerInvariant();

    private bool TakeFilter(string part)
    {
        var colon = part.IndexOf(':');

        if (colon < 0 || colon == part.Length - 1) return false;

        var value = part[(colon + 1)..];

        // "in" and "is" are taken for each other, so nobody has to remember which one goes with what.
        switch (part[..colon].ToLowerInvariant(), value.ToLowerInvariant())
        {
            case (LabelFilter, _):
                AddName(_labels, value);
                return true;
            case (ProjectFilter, _):
                AddName(_projects, value);
                return true;
            case ("in" or "is", "starred"):
                return IsStarred = true;
            case ("in" or "is", "inbox"):
                return IsInInbox = true;
            case ("in" or "is", "archive" or "archived"):
                return IsInArchive = true;
            default:
                return false;
        }
    }

    // As many as there can be words, so a long text does not become a long query.
    private static void AddName(List<string> names, string name)
    {
        if (names.Count < SearchPattern.MaxWords && !names.Contains(name, StringComparer.OrdinalIgnoreCase)) names.Add(name);
    }
}