using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// The rows of an item's subtasks with their add box, for <see cref="ItemRow"/> and <see cref="CardItem"/>. It
/// changes a subtask through the services and keeps nothing of what it is handed: the list or the board hears
/// of the change (<see cref="ChangeNotifier"/>) and reads the item again, with its subtasks.
/// </summary>
public partial class SubtaskRows(SubtaskService subtaskService, ItemService itemService, SubtaskDrag subtaskDrag) : CancellableComponent
{
    private ElementReference _addBox;
    private string _newText = "";
    private int? _renamingId;
    private int? _deletingId;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter, EditorRequired]
    public int ParentId { get; set; }

    /// <summary>
    /// The item's title, which the add box names for a screen reader.
    /// </summary>
    [Parameter, EditorRequired]
    public string ParentTitle { get; set; } = "";

    [Parameter, EditorRequired]
    public required IReadOnlyList<Subtask> Subtasks { get; set; }

    /// <summary>
    /// Whether the user may change the item, and so its subtasks; one who may only look gets no box and no buttons.
    /// </summary>
    [Parameter]
    public bool CanChange { get; set; }

    /// <summary>
    /// Where the rows stand: under a list's row, on a card or in the item's dialog.
    /// </summary>
    [Parameter]
    public SubtaskPlace Place { get; set; }

    /// <summary>
    /// Raised after a subtask was added, ticked, renamed, moved or deleted here, for whoever does not hear of a
    /// change by itself, as the item's dialog does not.
    /// </summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    /// <summary>
    /// The other items shown beside this one that a subtask can go under, which the menu of each subtask offers.
    /// </summary>
    [Parameter]
    public IReadOnlyList<(int Id, string Title)> Parents { get; set; } = [];

    /// <summary>
    /// Raised by Escape in the add box while the item has no subtask: whoever opened the box closes it.
    /// </summary>
    [Parameter]
    public EventCallback OnClose { get; set; }

    /// <summary>
    /// Raised with the item a subtask was moved under by the menu, so its subtasks can be shown.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnMovedUnder { get; set; }

    private bool IsOnCard => Place == SubtaskPlace.Card;

    // A row takes the density as a list's row or a card's item does; in the dialog it is a card's item with no step in.
    private string RowClass => Place switch
    {
        SubtaskPlace.List => "item-row list-group-item d-flex align-items-start md:align-items-center gap-3 ps-9 md:ps-12 pe-0",
        SubtaskPlace.Card => "card-item d-flex align-items-start md:align-items-center gap-2 ps-3 pe-1 py-1 rounded-3 bg-1 ms-6",
        _ => "card-item d-flex align-items-start md:align-items-center gap-2 ps-3 pe-1 py-1 rounded-3 bg-1"
    };

    // In a list the tick stands under its item's title, which the row's own padding does not reach from md up.
    private string IndentClass => Place == SubtaskPlace.List ? "md:ms-10" : "";

    // An item opened in a list with nothing under it was opened to add a subtask, so its box takes the focus.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || Place != SubtaskPlace.List || Subtasks.Count > 0 || !CanChange || IsReadOnly) return;

        try
        {
            await _addBox.FocusAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and with it the box to focus.
        }
    }

    // The box is left as it is: the browser emptied it as the form was sent, and what is typed by now is the next subtask's.
    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_newText)) return;

        await subtaskService.AddAsync(ParentId, _newText);
        await OnChanged.InvokeAsync();
    }

    private async Task CloseOnEscapeAsync(KeyboardEventArgs args)
    {
        if (args.Key != "Escape" || Subtasks.Count > 0) return;

        _newText = "";

        await OnClose.InvokeAsync();
    }

    // Under its own item a subtask goes before the one that is named, or below them all; under another it goes
    // to the end, and that item shows its subtasks.
    private async Task MoveAsync(Subtask subtask, int parentId, int? beforeId)
    {
        var isLast = Subtasks.Count == 1;

        await subtaskService.MoveUnderAsync(subtask.Id, parentId, beforeId);
        await OnChanged.InvokeAsync();

        if (parentId == ParentId) return;

        await OnMovedUnder.InvokeAsync(parentId);
        await CloseWhenEmptyAsync(isLast);
    }

    private async Task MakeItemAsync(Subtask subtask)
    {
        var isLast = Subtasks.Count == 1;

        await subtaskService.MakeItemAsync(subtask.Id);
        await OnChanged.InvokeAsync();
        await CloseWhenEmptyAsync(isLast);
    }

    // An item whose last subtask the menu sent away is closed, and not left open over an empty box.
    private async Task CloseWhenEmptyAsync(bool wasLast)
    {
        if (wasLast) await OnClose.InvokeAsync();
    }

    // A dragged subtask takes the place of the one it is dropped on: before it, or after it when it came from
    // above among the same subtasks, where "before" would leave it where it was.
    private async Task DropOnAsync(Subtask target)
    {
        var ids = Subtasks.Select(subtask => subtask.Id).ToList();
        var (from, onto) = (subtaskDrag.DraggedId is { } draggedId ? ids.IndexOf(draggedId) : -1, ids.IndexOf(target.Id));
        int? beforeId = from >= 0 && from < onto ? (onto + 1 < ids.Count ? ids[onto + 1] : null) : target.Id;

        await subtaskDrag.DropUnderAsync(ParentId, beforeId);
        await OnChanged.InvokeAsync();
    }

    // Dropped on the box that adds one, a subtask goes below them all.
    private async Task DropAtEndAsync()
    {
        await subtaskDrag.DropUnderAsync(ParentId);
        await OnChanged.InvokeAsync();
    }

    private async Task RenameAsync(Subtask subtask, string title)
    {
        _renamingId = null;

        await itemService.SaveTextAsync(new ItemTextEdit(subtask.Id, new TextEdit(subtask.Title, title), new TextEdit("", "")));
        await OnChanged.InvokeAsync();
    }

    private async Task DeleteAsync(Subtask subtask)
    {
        _deletingId = null;

        await subtaskService.DeleteAsync(subtask.Id);
        await OnChanged.InvokeAsync();
    }
}