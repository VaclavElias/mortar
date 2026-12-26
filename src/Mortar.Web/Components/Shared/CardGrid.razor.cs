namespace Mortar.Web.Components.Shared;

/// <summary>
/// Sets the cards of a <see cref="Board"/> out in columns and hands each to its child content as a <see cref="CardPlace"/>.
/// It takes a card that is dropped at the end of a column and stores the move through <see cref="CardArrangementService"/>;
/// a card dropped on another card is that card's to take (<see cref="ProjectCard"/>). The page hears of either from
/// <see cref="ChangeNotifier"/> and loads the board again.
/// </summary>
public partial class CardGrid(CardArrangementService arrangementService) : CancellableComponent
{
    [Parameter, EditorRequired]
    public required Board Board { get; set; }

    /// <summary>
    /// The arrangement the page shows: its view and the number of columns the window has room for. It is null
    /// until the browser has said how wide the window is.
    /// </summary>
    [Parameter]
    public ArrangementKey? Arrangement { get; set; }

    /// <summary>
    /// The layout, which gives the cards their widths while the number of columns is not known.
    /// </summary>
    [Parameter]
    public CardLayout Layout { get; set; }

    /// <summary>
    /// What is dragged on the page, shared with its cards.
    /// </summary>
    [Parameter, EditorRequired]
    public required CardDrag Drag { get; set; }

    /// <summary>
    /// Raised after the grid changed <see cref="Drag"/>, so the page draws every card again.
    /// </summary>
    [Parameter]
    public EventCallback OnDragChanged { get; set; }

    /// <summary>
    /// One card. Give its outermost element a key, so a card that moves in its column is moved and not drawn
    /// again. One that changes column is made anew, a column being another parent.
    /// </summary>
    [Parameter, EditorRequired]
    public required RenderFragment<CardPlace> ChildContent { get; set; }

    private List<List<CardPlace>> PlacesOn(Board board)
    {
        if (Arrangement is not { } arrangement) return board.Cards.Select(card => new List<CardPlace> { new(card, null, 0, 0, 1) }).ToList();

        return board.ColumnsFor(arrangement.ColumnCount)
            .Select((cards, column) => cards.Select((card, row) => new CardPlace(card, arrangement, column, row, cards.Count)).ToList())
            .ToList();
    }

    private async Task EnterEndAsync(int column)
    {
        Drag.EnterEndOf(column);

        await OnDragChanged.InvokeAsync();
    }

    // The cards load again when the page hears of the move from the service.
    private async Task DropAtEndAsync(int column)
    {
        var card = Drag.Card;

        Drag.End();
        await OnDragChanged.InvokeAsync();

        if (card is null || Arrangement is null) return;

        await arrangementService.MoveToEndAsync(Arrangement, card.ProjectId, column);
    }
}