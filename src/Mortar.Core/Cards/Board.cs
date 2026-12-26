namespace Mortar.Core;

/// <summary>
/// The cards page as it is read (<c>BoardQueries</c>) and as the page holds it: the cards, where each goes for
/// any number of columns, and each item once, by its id. An item that is on two cards is one item here, so what
/// changes of it shows on both.
/// </summary>
public sealed class Board
{
    private readonly Dictionary<int, BoardItem> _items;
    private readonly Dictionary<int, BoardCard> _cards;
    private readonly CardPlaces _places;
    private readonly int _waitingCount;

    /// <param name="cards">The cards the page shows.</param>
    /// <param name="items">The items on them, each once.</param>
    /// <param name="places">Where the cards go. Without it nothing is arranged, and the cards are dealt as they are given.</param>
    public Board(IReadOnlyList<BoardCard> cards, IEnumerable<BoardItem> items, CardPlaces? places = null)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(items);

        _cards = cards.ToDictionary(card => card.ProjectId);
        _places = places ?? new CardPlaces(null, cards.Select(card => card.ProjectId).ToList(), []);
        _items = items.ToDictionary(item => item.Id);

        Cards = CardsOf(_places.Cards);
    }

    // A board that follows another: the cards as they are to be shown, with what was read beside them.
    private Board(Dictionary<int, BoardCard> cards, Board read, int waitingCount)
    {
        _cards = cards;
        _items = read._items;
        _places = read._places;
        _waitingCount = waitingCount;

        Cards = CardsOf(_places.Cards);
    }

    /// <summary>
    /// The cards in the order they are dealt in at a width the user arranged nothing for (<see cref="CardPlaces.Cards"/>).
    /// </summary>
    public IReadOnlyList<BoardCard> Cards { get; }

    /// <summary>
    /// Whether the view shown has an arrangement of its own for any number of columns. While it has none, the
    /// cards read across in the order of <see cref="Cards"/> at every width.
    /// </summary>
    public bool HasArrangements => _places.HasArrangements;

    /// <summary>
    /// Whether the view shown has an arrangement of its own for this number of columns, which a reset would forget.
    /// </summary>
    public bool IsArranged(int columnCount) => _places.IsArranged(columnCount);

    /// <summary>
    /// The cards in their columns, from left to right, each column from the top.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<BoardCard>> ColumnsFor(int columnCount) =>
        _places.For(columnCount).ConvertAll(CardsOf);

    /// <summary>
    /// How many items of the board are held back and shown on no card they are new to (<see cref="Following"/>).
    /// </summary>
    public int WaitingCount => _waitingCount;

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

    /// <summary>
    /// This board, as it was just read, for a page that shows another: the cards, where they go and what every
    /// item says are as they were read, and on a card that was shown the items keep the order they are shown in
    /// (<see cref="ShownOrder"/>), so that nothing moves under the user's hand. An item that is new to a card
    /// comes in where the card has it now, unless it is held back; a card that is new shows all it has.
    /// </summary>
    /// <param name="shown">The board the page shows, of the same view.</param>
    /// <param name="held">The items that do not come in yet on a card that does not show them.</param>
    public Board Following(Board shown, IReadOnlySet<int>? held = null)
    {
        ArgumentNullException.ThrowIfNull(shown);

        var cards = new Dictionary<int, BoardCard>(_cards.Count);
        var waiting = new HashSet<int>();

        foreach (var (projectId, card) in _cards)
        {
            if (shown._cards.GetValueOrDefault(projectId) is not { } before)
            {
                cards[projectId] = card;
                continue;
            }

            var order = ShownOrder.Merge(before.ItemIds, card.ItemIds, held);

            waiting.UnionWith(card.ItemIds.Except(order));
            cards[projectId] = card with { ItemIds = order };
        }

        return new Board(cards, this, waiting.Count);
    }

    private IReadOnlyList<BoardCard> CardsOf(IEnumerable<int> projectIds) =>
        projectIds.Select(projectId => _cards.GetValueOrDefault(projectId)).OfType<BoardCard>().ToList();
}