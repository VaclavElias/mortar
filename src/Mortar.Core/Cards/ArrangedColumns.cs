using System.Text.Json;

namespace Mortar.Core;

/// <summary>
/// The columns of an arrangement, from left to right, each a list of project ids from the top: how they are
/// stored as text, read across and dealt.
/// </summary>
public static class ArrangedColumns
{
    /// <summary>
    /// Reads columns from the text they are stored as, <c>[[1,7],[3],[],[9]]</c>. Text that is anything else,
    /// a list of numbers or a column that is missing, gives <c>null</c>: it counts as no arrangement.
    /// </summary>
    public static List<List<int>>? Read(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        try
        {
            var columns = JsonSerializer.Deserialize<List<List<int>?>>(text);

            return columns is null || columns.Contains(null) ? null : columns.OfType<List<int>>().ToList();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Writes columns as the text they are stored as.
    /// </summary>
    public static string Write(IReadOnlyList<IReadOnlyList<int>> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        return JsonSerializer.Serialize(columns);
    }

    /// <summary>
    /// The cards as they read across the columns: the first of every column, then the second of every column.
    /// </summary>
    public static List<int> ReadAcross(IReadOnlyList<IReadOnlyList<int>> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        var cards = new List<int>();
        var longest = columns.Count == 0 ? 0 : columns.Max(column => column.Count);

        for (var row = 0; row < longest; row++)
        {
            cards.AddRange(columns.Where(column => row < column.Count).Select(column => column[row]));
        }

        return cards;
    }

    /// <summary>
    /// Deals the cards into columns, left to right and then again from the left, so they read across in their order
    /// and one that does not fit in the first row goes straight under the card above it. Their heights are not
    /// looked at. There are always as many columns as asked for, some empty when the cards are few.
    /// </summary>
    public static List<List<int>> Deal(IReadOnlyList<int> cards, int columnCount)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentOutOfRangeException.ThrowIfLessThan(columnCount, 1);

        var columns = Enumerable.Range(0, columnCount).Select(_ => new List<int>()).ToList();

        for (var index = 0; index < cards.Count; index++)
        {
            columns[index % columnCount].Add(cards[index]);
        }

        return columns;
    }
}