namespace Mortar.Web.Components.Shared;

/// <summary>
/// The part of <see cref="ItemDialog"/> that shows an item's subtasks and makes the item a subtask of another.
/// It keeps nothing of the item: the dialog reads it again when it is told of a change
/// (<see cref="OnChanged"/>), since a change made in the dialog's own window is not one it hears of by itself.
/// </summary>
public partial class ItemSubtasks(ItemQueries itemQueries, SubtaskService subtaskService) : CancellableComponent
{
    private readonly string _selectId = $"subtask-of-{Guid.NewGuid():N}";
    private List<ItemTitle> _parents = [];
    private int _chosenId;
    private string? _refusal;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter, EditorRequired]
    public required ItemDetails Item { get; set; }

    /// <summary>
    /// Whether the user may change the item, and it is not archived.
    /// </summary>
    [Parameter]
    public bool CanChange { get; set; }

    /// <summary>
    /// Raised after a subtask was added, changed, moved or deleted here, so the dialog reads its item again.
    /// </summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    /// <summary>
    /// Raised before the item is made a subtask, so the dialog stores what was typed: notes that are typed and
    /// not stored yet are notes, and the item is refused for them.
    /// </summary>
    [Parameter]
    public EventCallback OnStoring { get; set; }

    /// <summary>
    /// Raised after the item was made a subtask, so the dialog closes.
    /// </summary>
    [Parameter]
    public EventCallback OnMadeSubtask { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (CanChange) _parents = await itemQueries.GetPossibleParentsAsync(Item.Id, DisposalToken);
    }

    // The box goes back to "Choose an item" whatever comes of it: a refusal is said in the line below.
    private async Task MakeSubtaskOfAsync(int parentId)
    {
        _chosenId = 0;
        _refusal = null;

        if (parentId == 0) return;

        await OnStoring.InvokeAsync();

        var move = await subtaskService.MoveUnderAsync(Item.Id, parentId);

        if (move == SubtaskMove.Moved)
        {
            await OnMadeSubtask.InvokeAsync();

            return;
        }

        _refusal = move.Refusal() ?? (move == SubtaskMove.ReadOnly ? null : "One of the two is gone, or you may no longer change it.");
    }
}