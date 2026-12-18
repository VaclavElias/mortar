using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One project as a card on the cards page: its header, by which it is dragged, the box that captures straight
/// into the project, and its items, each ticked, archived, opened and dragged from here. What crosses cards is
/// the page's: the card tells <see cref="Drag"/> what is picked up and hands a drop to <see cref="OnDrop"/>.
/// </summary>
public partial class ProjectCard(ItemService itemService, ProjectService projectService, LabelDrag labelDrag) : CancellableComponent
{
    private bool _isAdding;
    private bool _isFocusDue;
    private string _newTitle = "";
    private ElementReference _titleInput;
    private int _refusedTicks;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// The project with its items, as <see cref="ProjectService.GetBoardAsync"/> gives it.
    /// </summary>
    [Parameter, EditorRequired]
    public required Project Project { get; set; }

    /// <summary>
    /// The card before this one, where "Move earlier" goes; none for the first card and for the one after the inbox.
    /// </summary>
    [Parameter]
    public Project? Earlier { get; set; }

    /// <summary>
    /// The card after this one, where "Move later" goes; none for the last card.
    /// </summary>
    [Parameter]
    public Project? Later { get; set; }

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
    /// Raised after this card changed <see cref="Drag"/>, so the page draws every card again.
    /// </summary>
    [Parameter]
    public EventCallback OnDragChanged { get; set; }

    /// <summary>
    /// Raised when what is dragged is dropped on this card, with this card's project.
    /// </summary>
    [Parameter]
    public EventCallback<Project> OnDrop { get; set; }

    /// <summary>
    /// Raised with an item's id when its title is pressed.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnOpenItem { get; set; }

    /// <summary>
    /// Raised after an item left this card, so the page loads the cards again.
    /// </summary>
    [Parameter]
    public EventCallback OnItemsChanged { get; set; }

    // The add box exists only after the render that follows its button, so it is focused here.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isFocusDue) return;

        _isFocusDue = false;

        if (!_isAdding) return;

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

    // The cards load again when they hear of the move from the service.
    private async Task MoveAsync(Project? target)
    {
        if (target is null) return;

        await projectService.MoveAsync(Project.Id, target.Id, DisposalToken);
    }

    private void ToggleAdding()
    {
        _isAdding = !_isAdding;
        _isFocusDue = _isAdding;
        _newTitle = "";
    }

    private void CloseOnEscape(KeyboardEventArgs args)
    {
        if (args.Key == "Escape") ToggleAdding();
    }

    // The box stays open after an item is added, ready for the next one. The cards load the new item when they hear of it.
    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_newTitle)) return;

        await itemService.CaptureAsync(_newTitle, Project.Id, DisposalToken);
        _newTitle = "";
    }

    // A ticked item stays where it is until the cards are next loaded, so a wrong tick is easy to undo.
    private async Task ToggleDoneAsync(Item item)
    {
        await itemService.SetDoneAsync(item.Id, !item.IsDone, DisposalToken);

        // Nothing was stored for a read-only user, and the browser has drawn the tick already: a new key draws the box again.
        if (IsReadOnly)
        {
            _refusedTicks++;
            return;
        }

        item.IsDone = !item.IsDone;
    }

    private async Task ArchiveAsync(Item item)
    {
        await itemService.SetArchivedAsync(item.Id, true, DisposalToken);
        await OnItemsChanged.InvokeAsync();
    }

    private async Task OpenOnKeyAsync(KeyboardEventArgs args, Item item)
    {
        if (args.Key is "Enter" or " ") await OnOpenItem.InvokeAsync(item.Id);
    }
}