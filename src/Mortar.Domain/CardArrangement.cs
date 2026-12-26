namespace Mortar.Domain;

/// <summary>
/// Where a user put the cards of the cards page: one row for a view, or for all the cards, set out in a number
/// of columns. A window that shows another number of columns has a row of its own.
/// </summary>
public class CardArrangement
{
    /// <summary>
    /// The most columns an arrangement can have: the parts of Bootstrap's grid.
    /// </summary>
    public const int MaxColumnCount = 12;

    public int Id { get; set; }

    public int UserId { get; set; }

    /// <summary>
    /// The view whose cards are arranged; <c>null</c> is all the cards.
    /// </summary>
    public int? ViewId { get; set; }

    /// <summary>
    /// How many columns the cards are set out in; <c>null</c> marks the user's default order, one list, which
    /// the cards are dealt from wherever nothing is arranged. Script 009 wrote it, from the positions the cards
    /// had then: nothing overwrites it, and a user who came later has none.
    /// </summary>
    public int? ColumnCount { get; set; }

    /// <summary>
    /// The columns from left to right as JSON, each with the ids of its projects from the top:
    /// <c>[[1,7],[3],[],[9]]</c>. An id whose project is gone or not shown is passed over when it is read.
    /// </summary>
    public required string Columns { get; set; }

    public DateTime ChangedAt { get; set; }

    /// <summary>
    /// A value the database changes with every write to the row. A move is applied to the row as it was read,
    /// and stored only while the row still has this value.
    /// </summary>
    public byte[] Version { get; set; } = [];
}