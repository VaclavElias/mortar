namespace Mortar.Services;

/// <summary>
/// The cards page as it is read (<see cref="BoardQueries"/>) and as the page holds it: the cards in the user's
/// order, and each item once, by its id. An item that is on two cards is one item here, so what changes of it
/// shows on both.
/// </summary>
public sealed class Board
{
    private readonly Dictionary<int, BoardItem> _items;

    public Board(IReadOnlyList<BoardCard> cards, IEnumerable<BoardItem> items)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(items);

        Cards = cards;
        _items = items.ToDictionary(item => item.Id);
    }

    /// <summary>
    /// The cards: the inbox, then the others in the user's order.
    /// </summary>
    public IReadOnlyList<BoardCard> Cards { get; }

    /// <summary>
    /// The item of an id, or null when the board holds none.
    /// </summary>
    public BoardItem? Find(int itemId) => _items.GetValueOrDefault(itemId);

    /// <summary>
    /// The items of a card, in the card's order.
    /// </summary>
    public IEnumerable<BoardItem> ItemsOn(BoardCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        return card.ItemIds.Select(Find).OfType<BoardItem>();
    }

    /// <summary>
    /// The card a move earlier goes past, the one before this among the cards shown, which in a view are the
    /// view's: none for the first card and for the one after the inbox, which is no place to move to.
    /// </summary>
    public BoardCard? Before(BoardCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        var place = PlaceOf(card);

        return place > 0 && !Cards[place - 1].IsInbox ? Cards[place - 1] : null;
    }

    /// <summary>
    /// The card a move later goes past, the one after this among the cards shown: none for the last card.
    /// </summary>
    public BoardCard? After(BoardCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        var place = PlaceOf(card);

        return place >= 0 && place < Cards.Count - 1 ? Cards[place + 1] : null;
    }

    /// <summary>
    /// Takes in how a tick ended: the item is done as the answer says it is stored, wherever it is shown, and
    /// stays in its place on every card. Says whether that changed anything: an answer that says nothing of what
    /// is stored, one for an item the board does not hold and one that was taken in already change nothing.
    /// </summary>
    public bool Apply(ItemDoneResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsDone is not { } isDone || Find(result.ItemId) is not { } item || item.IsDone == isDone) return false;

        _items[item.Id] = item with { IsDone = isDone };

        return true;
    }

    private int PlaceOf(BoardCard card)
    {
        for (var place = 0; place < Cards.Count; place++)
        {
            if (Cards[place].ProjectId == card.ProjectId) return place;
        }

        return -1;
    }
}