namespace Mortar.Web.Components.Shared;

/// <summary>
/// What is dragged on the cards page, an item or a whole card, and what it is over: a card, or the end of a column,
/// which only a card can be dropped on. The page keeps one, hands it to every card and to the grid for as long as
/// it lives, and whatever takes a drop asks it what was dropped; the browser's own drag data is not needed.
/// </summary>
public sealed class CardDrag
{
    private int? _overProjectId;
    private int? _overColumn;

    /// <summary>
    /// The dragged item with the card it was picked up from, while an item is dragged.
    /// </summary>
    public (BoardItem Item, BoardCard From)? Item { get; private set; }

    /// <summary>
    /// The dragged card, while a card is dragged.
    /// </summary>
    public BoardCard? Card { get; private set; }

    public bool IsDragging => Item is not null || Card is not null;

    public void Start(BoardItem item, BoardCard from)
    {
        Item = (item, from);
        Card = null;
    }

    public void Start(BoardCard card)
    {
        Card = card;
        Item = null;
    }

    /// <summary>
    /// What is dragged is over a card now: an item goes into it, and a card takes its place.
    /// </summary>
    public void Enter(BoardCard card)
    {
        if (!IsDragging) return;

        _overProjectId = card.ProjectId;
        _overColumn = null;
    }

    /// <summary>
    /// A dragged card is over the end of a column now, counted from 0 at the left. An item has no place there.
    /// </summary>
    public void EnterEndOf(int column)
    {
        if (Card is null) return;

        _overColumn = column;
        _overProjectId = null;
    }

    public void End()
    {
        Item = null;
        Card = null;
        _overProjectId = null;
        _overColumn = null;
    }

    public bool IsOver(BoardCard card) => _overProjectId == card.ProjectId;

    public bool IsOverEndOf(int column) => _overColumn == column;

    /// <summary>
    /// Whether the item, as shown on this card, is the one being dragged away.
    /// </summary>
    public bool IsLeaving(BoardItem item, BoardCard card) => Item is { } dragged && dragged.Item.Id == item.Id && dragged.From.ProjectId == card.ProjectId;

    public bool IsMoving(BoardCard card) => Card?.ProjectId == card.ProjectId;
}