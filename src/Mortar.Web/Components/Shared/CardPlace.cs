namespace Mortar.Web.Components.Shared;

/// <summary>
/// A card with where it stands on the cards page: which arrangement the page shows, the card's column, counted from 0
/// at the left, its row from the top and how many cards the column has. <see cref="CardGrid"/> makes one for each card
/// it sets out. Until the window's width is known there is no arrangement, and the card cannot be moved.
/// </summary>
public sealed record CardPlace(BoardCard Card, ArrangementKey? Arrangement, int Column, int Row, int RowCount)
{
    /// <summary>
    /// Whether the card has somewhere to go that way: a card above or below it, or a column beside its own.
    /// </summary>
    public bool CanMove(CardDirection direction) => Arrangement is { } arrangement && direction switch
    {
        CardDirection.Up => Row > 0,
        CardDirection.Down => Row < RowCount - 1,
        CardDirection.Left => Column > 0,
        _ => Column < arrangement.ColumnCount - 1
    };
}