using System.Text;

namespace Mortar.Core;

/// <summary>
/// Writes items out as Markdown, to be copied and pasted somewhere else.
/// </summary>
public static class ItemMarkdown
{
    /// <summary>
    /// Returns the items as one task list: a box with each title, ticked when the item is done, and an item's body
    /// under its title, indented so that it belongs to the box and keeps its own lists and paragraphs.
    /// Lines end with a line feed.
    /// </summary>
    public static string ToList(IEnumerable<ItemSummary> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var builder = new StringBuilder();

        foreach (var item in items)
        {
            Append(builder, item.Title, item.Body, item.IsDone);
        }

        return builder.ToString().TrimEnd('\n');
    }

    /// <summary>
    /// Returns one item as <see cref="ToList"/> writes it, for an item that is copied by itself, from a list's
    /// row or from a card.
    /// </summary>
    public static string ToEntry(string title, string body, bool isDone)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(body);

        var builder = new StringBuilder();
        Append(builder, title, body, isDone);

        return builder.ToString().TrimEnd('\n');
    }

    private static void Append(StringBuilder builder, string title, string body, bool isDone)
    {
        builder.Append(isDone ? "- [x] " : "- [ ] ").Append(title).Append('\n');

        if (string.IsNullOrWhiteSpace(body)) return;

        // Blank lines stay empty, so the copy has no trailing spaces.
        foreach (var line in body.ReplaceLineEndings("\n").Trim('\n').Split('\n', StringSplitOptions.None))
        {
            var trimmedLine = line.TrimEnd();
            if (trimmedLine.Length > 0) builder.Append("  ").Append(trimmedLine);

            builder.Append('\n');
        }
    }
}