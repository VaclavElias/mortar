namespace Mortar.Core;

/// <summary>
/// The moves of a card within an arrangement, made to its columns in place. Each says whether it changed anything:
/// a card or a place that is not there, and a card that stands there already, change nothing.
/// </summary>
public static class CardMoves
{
    /// <summary>
    /// The card takes the place another card has: in another column that card and those below it move down,
    /// and in its own column the cards between the two each move one place towards where it came from.
    /// </summary>
    public static bool Onto(List<List<int>> columns, int card, int target)
    {
        ArgumentNullException.ThrowIfNull(columns);

        if (card == target || PlaceOf(columns, target) is not var (column, row)) return false;

        return Put(columns, card, column, row);
    }

    /// <summary>
    /// The card goes to the end of a column, which may be empty or its own.
    /// </summary>
    public static bool ToEndOf(List<List<int>> columns, int card, int column)
    {
        ArgumentNullException.ThrowIfNull(columns);

        if (column < 0 || column >= columns.Count) return false;

        return Put(columns, card, column, columns[column].Count);
    }

    /// <summary>
    /// The card goes one place up or down its column, or into the column beside it at the height it has,
    /// which is that column's end when the column is shorter.
    /// </summary>
    public static bool Towards(List<List<int>> columns, int card, CardDirection direction)
    {
        ArgumentNullException.ThrowIfNull(columns);

        if (PlaceOf(columns, card) is not var (column, row)) return false;

        var (toColumn, toRow) = direction switch
        {
            CardDirection.Up => (column, row - 1),
            CardDirection.Down => (column, row + 1),
            CardDirection.Left => (column - 1, row),
            _ => (column + 1, row)
        };

        if (toColumn < 0 || toColumn >= columns.Count || toRow < 0) return false;

        return Put(columns, card, toColumn, toRow);
    }

    // Takes the card out and puts it in at a row of a column, counted before it was taken out, or at the column's
    // end when that is nearer.
    private static bool Put(List<List<int>> columns, int card, int toColumn, int toRow)
    {
        if (PlaceOf(columns, card) is not var (column, row)) return false;

        columns[column].RemoveAt(row);

        var place = Math.Min(toRow, columns[toColumn].Count);
        columns[toColumn].Insert(place, card);

        return column != toColumn || row != place;
    }

    private static (int Column, int Row)? PlaceOf(List<List<int>> columns, int card)
    {
        for (var column = 0; column < columns.Count; column++)
        {
            var row = columns[column].IndexOf(card);

            if (row >= 0) return (column, row);
        }

        return null;
    }
}