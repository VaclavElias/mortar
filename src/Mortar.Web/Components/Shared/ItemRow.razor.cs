namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item as a row of <see cref="ItemList"/>, with its done, star, project, label and archive actions.
/// The row changes its item through the service and says so with <see cref="OnChanged"/>; which rows are
/// selected and which one a dragged label is over are the list's to know.
/// </summary>
public partial class ItemRow(ItemService itemService) : CancellableComponent
{
    private int _refusedTicks;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter, EditorRequired]
    public required Item Item { get; set; }

    /// <summary>
    /// The user's projects, of which the row's menu offers those that can hold the item.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<Project> Projects { get; set; }

    /// <summary>
    /// The user's labels, of which the row's menu offers those of the item's projects.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<Label> Labels { get; set; }

    /// <summary>
    /// The project the list shows, when it shows one. Its own chip is left off the row.
    /// </summary>
    [Parameter]
    public int? ProjectId { get; set; }

    [Parameter]
    public bool IsSelected { get; set; }

    /// <summary>
    /// A dragged label is over this row.
    /// </summary>
    [Parameter]
    public bool IsDropTarget { get; set; }

    /// <summary>
    /// Raised when the box that selects the row is ticked or cleared.
    /// </summary>
    [Parameter]
    public EventCallback OnSelect { get; set; }

    /// <summary>
    /// Raised when the title is pressed.
    /// </summary>
    [Parameter]
    public EventCallback OnOpen { get; set; }

    /// <summary>
    /// Raised after the row changed its item in a way the list must load again for. A tick does not raise it:
    /// a ticked item stays where it is until the list is next loaded, so a wrong tick is easy to undo.
    /// </summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    [Parameter]
    public EventCallback OnDragEnter { get; set; }

    [Parameter]
    public EventCallback OnDrop { get; set; }

    private bool IsLit => IsSelected || IsDropTarget;

    private async Task ToggleDoneAsync()
    {
        await itemService.SetDoneAsync(Item.Id, !Item.IsDone, DisposalToken);

        // Nothing was stored for a read-only user, and the browser has drawn the tick already: a new key draws the box again.
        if (IsReadOnly)
        {
            _refusedTicks++;
            return;
        }

        Item.IsDone = !Item.IsDone;
    }

    private async Task ToggleStarredAsync()
    {
        await itemService.SetStarredAsync(Item.Id, !Item.IsStarred, DisposalToken);
        await OnChanged.InvokeAsync();
    }

    private async Task ToggleArchivedAsync()
    {
        await itemService.SetArchivedAsync(Item.Id, !Item.IsArchived, DisposalToken);
        await OnChanged.InvokeAsync();
    }

    private async Task SetInProjectAsync(Project project, bool isIn)
    {
        await itemService.SetInProjectAsync(Item.Id, project.Id, isIn, DisposalToken);
        await OnChanged.InvokeAsync();
    }

    private async Task SetLabelAsync(Label label, bool isOn)
    {
        await itemService.SetLabelAsync(Item.Id, label.Id, isOn, DisposalToken);
        await OnChanged.InvokeAsync();
    }
}