namespace Mortar.Core;

/// <summary>
/// Where the cards of one view go, for any number of columns a window may show. It is made from the cards the view
/// shows and from what is stored of the user's arrangements, and both the board and a move ask it (<c>BoardQueries</c>,
/// <c>CardArrangementService</c>), so a move is applied to what the page shows.
/// </summary>
/// <remarks>
/// A number of columns that has an arrangement of its own in the view is set out as that says. Any other is dealt
/// from <see cref="Cards"/>. A stored id is matched against the cards shown: one that is gone or not in the view
/// is passed over, one that comes twice counts once, and an arrangement whose text cannot be read counts as none.
/// </remarks>
public sealed class CardPlaces
{
    private readonly List<int> _shown;
    private readonly Dictionary<int, List<List<int>>> _arranged = [];

    /// <param name="viewId">The view that is shown; <c>null</c> is all the cards.</param>
    /// <param name="shown">The cards the view shows, by project id, in the order they came to the user, the inbox first.</param>
    /// <param name="stored">The user's arrangements of the view and of all the cards, the default order among them.</param>
    public CardPlaces(int? viewId, IReadOnlyList<int> shown, IEnumerable<CardArrangement> stored)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(stored);

        _shown = shown.Distinct().ToList();

        // The one changed last comes first, and of two changed at the same time the one that was made later.
        var readable = new List<(CardArrangement Arrangement, List<List<int>> Columns)>();

        foreach (var arrangement in stored.OrderByDescending(arrangement => arrangement.ChangedAt).ThenByDescending(arrangement => arrangement.Id))
        {
            if (ArrangedColumns.Read(arrangement.Columns) is { } columns) readable.Add((arrangement, columns));
        }

        foreach (var (arrangement, columns) in readable)
        {
            if (arrangement.ViewId == viewId && arrangement.ColumnCount is { } columnCount) _arranged.TryAdd(columnCount, columns);
        }

        List<List<int>>? LastChanged(Func<CardArrangement, bool> isWanted) =>
            readable.Where(read => isWanted(read.Arrangement)).Select(read => read.Columns).FirstOrDefault();

        var source = LastChanged(arrangement => arrangement.ViewId == viewId && arrangement.ColumnCount is not null)
            ?? LastChanged(arrangement => arrangement.ViewId is null && arrangement.ColumnCount is not null)
            ?? LastChanged(arrangement => arrangement.ViewId is null && arrangement.ColumnCount is null)
            ?? [];

        var left = _shown.ToHashSet();
        var cards = Held(ArrangedColumns.ReadAcross(source), left);
        cards.AddRange(_shown.Where(left.Contains));

        Cards = cards;
    }

    /// <summary>
    /// The cards in the order they are dealt in where the number of columns shown has no arrangement of its own:
    /// those of the arrangement changed last in the view, or else in all the cards, or else of the default order,
    /// read across; then the cards it does not hold, in the order they came to the user.
    /// </summary>
    public IReadOnlyList<int> Cards { get; }

    /// <summary>
    /// Whether the view has an arrangement of its own for any number of columns. While it has none, every width
    /// shows the cards dealt from <see cref="Cards"/>.
    /// </summary>
    public bool HasArrangements => _arranged.Count > 0;

    /// <summary>
    /// Whether the view has an arrangement of its own for this number of columns.
    /// </summary>
    public bool IsArranged(int columnCount) => _arranged.ContainsKey(columnCount);

    /// <summary>
    /// The cards in their columns, each a list of project ids from the top. A card the arrangement does not hold,
    /// such as a new project's, goes to the bottom of the column with the fewest cards, the leftmost of equals.
    /// </summary>
    public List<List<int>> For(int columnCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(columnCount, 1);

        if (!_arranged.TryGetValue(columnCount, out var arranged)) return ArrangedColumns.Deal(Cards, columnCount);

        // A stored column beyond those asked for is not shown, so its cards count as not held.
        var left = _shown.ToHashSet();
        var columns = new List<List<int>>();

        for (var index = 0; index < columnCount; index++)
        {
            columns.Add(index < arranged.Count ? Held(arranged[index], left) : []);
        }

        foreach (var card in _shown.Where(left.Contains))
        {
            Shortest(columns).Add(card);
        }

        return columns;
    }

    // The cards of a list that are still left to place, in the list's order, each taken from those left.
    private static List<int> Held(List<int> cards, HashSet<int> left)
    {
        var held = new List<int>();

        foreach (var card in cards)
        {
            if (left.Remove(card)) held.Add(card);
        }

        return held;
    }

    private static List<int> Shortest(List<List<int>> columns)
    {
        var shortest = columns[0];

        foreach (var column in columns)
        {
            if (column.Count < shortest.Count) shortest = column;
        }

        return shortest;
    }
}