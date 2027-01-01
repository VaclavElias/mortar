using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One project as a card on the cards page: its header, by which it is dragged, its menu, which moves it as a drag
/// does, the box that captures straight into the project, and its items, each a <see cref="CardItem"/>. What crosses
/// cards is the page's to hold: the card tells <see cref="Drag"/> what is picked up and asks it what was dropped
/// here, an item, which it moves into its project, or a card, which takes its place; it hands a tick's answer to
/// <see cref="OnTicked"/> and keeps what is typed in its add box in <see cref="AddBoxes"/>.
/// </summary>
public partial class ProjectCard(ItemService itemService, ItemPlacementService placementService, CardArrangementService arrangementService, ExternalSprintQueries sprintQueries) : CancellableComponent
{
    // The moves of the card's menu, in its order.
    private static readonly (CardDirection Direction, IconName Icon, string Text)[] _moves =
    [
        (CardDirection.Up, IconName.ArrowUp, "Move up"),
        (CardDirection.Down, IconName.ArrowDown, "Move down"),
        (CardDirection.Left, IconName.ArrowLeft, "Move left"),
        (CardDirection.Right, IconName.ArrowRight, "Move right")
    ];

    // The items of this card whose subtasks are shown.
    private readonly OpenSubtasks _subtasks = new();

    // The stories of the card's sprints whose tasks are shown, and those that have any: work items of Azure
    // DevOps, whose numbers are not Mortar's, so they are kept apart.
    private readonly OpenSubtasks _sprintSubtasks = new();
    private IReadOnlyList<int> _sprintParentIds = [];

    private bool _isFocusDue;
    private ElementReference _titleInput;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// The project as a card, as <see cref="BoardQueries.GetAsync"/> gives it, with where it stands on the page.
    /// </summary>
    [Parameter, EditorRequired]
    public required CardPlace Place { get; set; }

    /// <summary>
    /// The board the card is on, which holds the card's items.
    /// </summary>
    [Parameter, EditorRequired]
    public required Board Board { get; set; }

    /// <summary>
    /// How an item shows its labels.
    /// </summary>
    [Parameter]
    public CardLabelDisplay Labels { get; set; }

    /// <summary>
    /// What is dragged on the page, shared by its cards.
    /// </summary>
    [Parameter, EditorRequired]
    public required CardDrag Drag { get; set; }

    /// <summary>
    /// The add boxes that are open on the page and their text, shared by its cards.
    /// </summary>
    [Parameter, EditorRequired]
    public required CardAddBoxes AddBoxes { get; set; }

    /// <summary>
    /// Raised after this card changed <see cref="Drag"/>, so the page draws every card again.
    /// </summary>
    [Parameter]
    public EventCallback OnDragChanged { get; set; }

    /// <summary>
    /// Raised with an item's id when its title is pressed.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnOpenItem { get; set; }

    /// <summary>
    /// Raised with the answer to a tick on this card, which the page takes in for every card that shows the item.
    /// </summary>
    [Parameter]
    public EventCallback<ItemDoneResult> OnTicked { get; set; }

    /// <summary>
    /// Raised after an item left this card, so the page loads the cards again.
    /// </summary>
    [Parameter]
    public EventCallback OnItemsChanged { get; set; }

    private BoardCard Card => Place.Card;

    // The add box exists only after the render that follows its button, so it is focused here: after the button
    // alone, and not when a card with an open box is drawn anew in another column.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isFocusDue) return;

        _isFocusDue = false;

        if (!AddBoxes.IsOpen(Card.ProjectId)) return;

        try
        {
            await _titleInput.FocusAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and with it the box to focus.
        }
    }

    private async Task ChangeDragAsync(Action change)
    {
        change();

        await OnDragChanged.InvokeAsync();
    }

    // The cards load again when the page hears of the move from the service.
    private async Task MoveAsync(CardDirection direction)
    {
        if (Place.Arrangement is not { } arrangement) return;

        await arrangementService.MoveAsync(arrangement, Card.ProjectId, direction);
    }

    // What is dragged was dropped on this card. A card takes this one's place, and the cards load again when the
    // page hears of the move from the service. An item moves here from the card it was picked up on, and the page
    // loads the cards again.
    private async Task DropAsync()
    {
        var (dragged, card) = (Drag.Item, Drag.Card);

        Drag.End();
        await OnDragChanged.InvokeAsync();

        if (card is not null)
        {
            if (Place.Arrangement is { } arrangement) await arrangementService.MoveOntoAsync(arrangement, card.ProjectId, Card.ProjectId);

            return;
        }

        if (dragged is not var (item, from) || from.ProjectId == Card.ProjectId) return;

        await placementService.MoveToProjectAsync(item.Id, from.ProjectId, Card.ProjectId);
        await OnItemsChanged.InvokeAsync();
    }

    private void ToggleAdding()
    {
        if (AddBoxes.IsOpen(Card.ProjectId))
        {
            AddBoxes.Close(Card.ProjectId);
            return;
        }

        AddBoxes.SetText(Card.ProjectId, "");
        _isFocusDue = true;
    }

    private void SetNewText(string? text) => AddBoxes.SetText(Card.ProjectId, text ?? "");

    private void CloseOnEscape(KeyboardEventArgs args)
    {
        if (args.Key == "Escape") AddBoxes.Close(Card.ProjectId);
    }

    // The box stays open after an item is added, ready for the next one. It is emptied in the browser as its form
    // is sent (wwwroot/boxes.js) and not here: an answer that emptied it would take with it what was typed
    // meanwhile, which is the next item's. Enter pressed twice adds one item, the second finding the box empty.
    // The cards load the new item when they hear of it.
    private async Task AddAsync()
    {
        var text = AddBoxes.TextOf(Card.ProjectId);

        if (string.IsNullOrWhiteSpace(text)) return;

        await itemService.CaptureAsync(text, Card.ProjectId);
    }

    private void SetAllSubtasks(List<int> parentIds, bool isOpen)
    {
        _subtasks.SetAll(parentIds, isOpen);
        _sprintSubtasks.SetAll(_sprintParentIds, isOpen);
    }
}