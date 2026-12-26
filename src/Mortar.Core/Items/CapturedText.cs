using System.Text.RegularExpressions;

namespace Mortar.Core;

/// <summary>
/// What is typed in an add box, read as a title and, after a colon, a list for the notes:
/// <c>Plot improvements: - Add a dropdown - Check the names</c>, or with boxes to tick,
/// <c>Plot improvements: [] Add a dropdown [x] Check the names</c>. A colon that no dash or box follows
/// belongs to the title, as does a dash with no colon before it. <c>#</c> means nothing here: it is kept
/// for GitHub's issue numbers.
/// </summary>
public sealed partial class CapturedText
{
    private CapturedText(string title, IReadOnlyList<string> entries, bool isChecklist)
    {
        Title = title;
        EntryCount = entries.Count;
        IsChecklist = isChecklist;
        Body = string.Join('\n', entries);
    }

    public string Title { get; }

    /// <summary>
    /// The notes, a Markdown list, or empty when only a title was typed.
    /// </summary>
    public string Body { get; }

    /// <summary>
    /// How many entries the list in the notes has.
    /// </summary>
    public int EntryCount { get; }

    /// <summary>
    /// Whether the entries of the list have boxes to tick.
    /// </summary>
    public bool IsChecklist { get; }

    /// <summary>
    /// Reads the text as it was typed. It checks nothing: a title can come out empty or too long.
    /// </summary>
    public static CapturedText Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var parts = TitleAndList.Match(text);

        if (!parts.Success) return new CapturedText(text.Trim(), [], false);

        var list = parts.Groups["list"].Value;
        var isChecklist = StartsWithBox.IsMatch(list);
        var entries = EntriesOf(list, isChecklist ? Box : Dash, isChecklist);

        // A list that is only begun is still a part of the title.
        return entries.Count == 0 ? new CapturedText(text.Trim(), [], false) : new CapturedText(parts.Groups["title"].Value.Trim(), entries, isChecklist);
    }

    // An entry runs from its mark to the next one. In a checklist only a box is a mark, so an entry can hold a dash.
    private static List<string> EntriesOf(string list, Regex mark, bool isChecklist)
    {
        var marks = mark.Matches(list);
        var entries = new List<string>();

        for (var index = 0; index < marks.Count; index++)
        {
            var start = marks[index].Index + marks[index].Length;
            var end = index + 1 < marks.Count ? marks[index + 1].Index : list.Length;
            var entry = list[start..end].Trim();

            if (entry.Length == 0) continue;

            var isTicked = marks[index].Groups["tick"].Value is "x" or "X";
            entries.Add(isChecklist ? $"- [{(isTicked ? 'x' : ' ')}] {entry}" : $"- {entry}");
        }

        return entries;
    }

    // A mark stands alone, with a space or an end on each side, so "semi-skimmed" and "string[]" are words.
    [GeneratedRegex(@"^(?<title>.*?\S)\s*:\s*(?<list>(?:-|\[[ xX]?\])(?:\s.*)?)$", RegexOptions.Singleline)]
    private static partial Regex TitleAndList { get; }

    [GeneratedRegex(@"^(?:-\s+)?\[[ xX]?\](?:\s|$)")]
    private static partial Regex StartsWithBox { get; }

    [GeneratedRegex(@"(?<=^|\s)(?:-\s+)?\[(?<tick>[ xX]?)\](?=\s|$)")]
    private static partial Regex Box { get; }

    [GeneratedRegex(@"(?<=^|\s)-(?=\s|$)")]
    private static partial Regex Dash { get; }
}