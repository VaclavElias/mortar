namespace Mortar.Web.Components.Shared;

/// <summary>
/// The subtask that is being dragged, for the circuit: its row says when a drag starts and ends
/// (<see cref="SubtaskRows"/>), and the row of an item or of another subtask that it is dropped on asks here
/// what was dragged and has it moved. The browser's own drag data is not needed. The list or the board hears of
/// the move from the service and reads again.
/// </summary>
public sealed class SubtaskDrag(SubtaskService subtaskService)
{
    /// <summary>
    /// The dragged subtask's id, or null while none is dragged.
    /// </summary>
    public int? DraggedId { get; private set; }

    public void Start(int subtaskId) => DraggedId = subtaskId;

    // The browser ends a drag after the drop, which has emptied this already.
    public void End() => DraggedId = null;

    /// <summary>
    /// Puts the dragged subtask under the item it was dropped on, before the given subtask of that item or below
    /// them all, and says whether a subtask was dragged at all.
    /// </summary>
    public async Task<bool> DropUnderAsync(int parentId, int? beforeId = null)
    {
        if (DraggedId is not { } subtaskId) return false;

        DraggedId = null;

        await subtaskService.MoveUnderAsync(subtaskId, parentId, beforeId);

        return true;
    }
}