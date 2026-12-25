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
            builder.Append(item.IsDone ? "- [x] " : "- [ ] ").Append(item.Title).Append('\n');
            if (string.IsNullOrWhiteSpace(item.Body)) continue;

            // Blank lines stay empty, so the copy has no trailing spaces.
            foreach (var line in item.Body.ReplaceLineEndings("\n").Trim('\n').Split('\n', StringSplitOptions.None))
            {
                var trimmedLine = line.TrimEnd();
                if (trimmedLine.Length > 0) builder.Append("  ").Append(trimmedLine);

                builder.Append('\n');
            }
        }

        return builder.ToString().TrimEnd('\n');
    }
}