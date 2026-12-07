namespace Mortar.Web.Components.Shared;

/// <summary>
/// How the cards page sets its cards out: how many go side by side in a layout at each width of the window,
/// and which card goes in which column.
/// </summary>
public static class CardColumns
{
    // The cards side by side in each layout, at each ScreenBreakpoint from Narrow to Xxl. Each number divides twelve,
    // the parts of Bootstrap's grid, so the same table gives the grid classes.
    private static readonly Dictionary<CardLayout, int[]> _counts = new()
    {
        [CardLayout.Wide] = [1, 1, 2, 2, 3],
        [CardLayout.Standard] = [1, 2, 2, 3, 4],
        [CardLayout.Narrow] = [1, 3, 3, 4, 6],
        [CardLayout.Gradual] = [1, 2, 3, 4, 6]
    };

    private static readonly string[] _prefixes = ["", "md:", "lg:", "xl:", "2xl:"];

    /// <summary>
    /// How many cards go side by side in a layout at a width of the window.
    /// </summary>
    public static int CountOf(CardLayout layout, ScreenBreakpoint breakpoint) => _counts[layout][(int)breakpoint];

    /// <summary>
    /// The grid classes that give one card its width in a layout at every width, such as
    /// <c>col-12 md:col-6 xl:col-4 2xl:col-3</c>: for the page before it knows the window's width.
    /// </summary>
    public static string ClassesOf(CardLayout layout)
    {
        var counts = _counts[layout];
        var classes = new List<string>();

        for (var index = 0; index < counts.Length; index++)
        {
            if (index == 0 || counts[index] != counts[index - 1]) classes.Add($"{_prefixes[index]}col-{12 / counts[index]}");
        }

        return string.Join(' ', classes);
    }

    /// <summary>
    /// Deals the cards into columns, left to right and then again from the left, so the cards read across in their order
    /// and one that does not fit in the first row goes straight under the card above it. Their heights are not looked at.
    /// There are always as many columns as asked for, some empty when the cards are few.
    /// </summary>
    public static List<List<T>> Deal<T>(IReadOnlyList<T> cards, int columnCount)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentOutOfRangeException.ThrowIfNegative(columnCount);

        var columns = Enumerable.Range(0, columnCount).Select(_ => new List<T>()).ToList();

        for (var index = 0; index < cards.Count && columnCount > 0; index++)
        {
            columns[index % columnCount].Add(cards[index]);
        }

        return columns;
    }
}