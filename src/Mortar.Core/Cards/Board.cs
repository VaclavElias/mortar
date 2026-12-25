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

    private IReadOnlyList<BoardCard> CardsOf(IEnumerable<int> projectIds) =>
        projectIds.Select(projectId => _cards.GetValueOrDefault(projectId)).OfType<BoardCard>().ToList();
}