namespace Mortar.Web.Components.Shared;

/// <summary>
/// What is dragged on the cards page, an item or a whole card, and the card it is over. The page keeps one, hands it to every card
/// for as long as it lives and asks it when something is dropped; the browser's own drag data is not needed.
/// </summary>
public sealed class CardDrag
{
    private int? _overProjectId;

    /// <summary>
    /// The dragged item with the card it was picked up from, while an item is dragged.
    /// </summary>
    public (BoardItem Item, BoardCard From)? Item { get; private set; }

    /// <summary>
    /// The dragged card, while a card is dragged.
    /// </summary>
    public BoardCard? Card { get; private set; }

    public void Start(BoardItem item, BoardCard from)
    {
        Item = (item, from);
        Card = null;
    }

    // The inbox is always the first card, so it is not picked up.
    public void Start(BoardCard card)
    {
        if (card.IsInbox) return;

        Card = card;
        Item = null;
    }

    /// <summary>
    /// What is dragged is over a card now. A dragged card cannot take the inbox's place, so the inbox is not lit for one.
    /// </summary>
    public void Enter(BoardCard card)
    {
        if (Item is null && Card is null) return;

        _overProjectId = Card is not null && card.IsInbox ? null : card.ProjectId;
    }

    public void End()
    {
        Item = null;
        Card = null;
        _overProjectId = null;
    }

    public bool IsOver(BoardCard card) => _overProjectId == card.ProjectId;

    /// <summary>
    /// Whether the item, as shown on this card, is the one being dragged away.
    /// </summary>
    public bool IsLeaving(BoardItem item, BoardCard card) => Item is { } dragged && dragged.Item.Id == item.Id && dragged.From.ProjectId == card.ProjectId;

    public bool IsMoving(BoardCard card) => Card?.ProjectId == card.ProjectId;
}