using Microsoft.AspNetCore.Components.Web;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item as a row of <see cref="ItemList"/>, with its done, star, project, label and archive actions.
/// The row changes its item through the service and says so with <see cref="OnChanged"/>; the item itself,
/// which rows are selected and which one a dragged label is over are the list's to know.
/// </summary>
public partial class ItemRow(ItemService itemService, ItemPlacementService placementService, Clipboard clipboard, SubtaskDrag subtaskDrag) : CancellableComponent
{
    [Parameter, EditorRequired]
    public required ItemSummary Item { get; set; }

    /// <summary>
    /// The user's projects, of which the row's menu offers those that can hold the item.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<ProjectSummary> Projects { get; set; }

    /// <summary>
    /// The user's labels, of which the row's menu offers those of the item's projects.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<Label> Labels { get; set; }

    /// <summary>
    /// The items the list shows, of which a subtask of this row is offered those it can go under.
    /// </summary>
    [Parameter]
    public IReadOnlyList<ItemSummary> Items { get; set; } = [];

    /// <summary>
    /// The project the list shows, when it shows one. Its own chip is left off the row.
    /// </summary>
    [Parameter]
    public int? ProjectId { get; set; }

    /// <summary>
    /// The row says the day its item was archived in the place of the day it was added, as the archive's rows do.
    /// </summary>
    [Parameter]
    public bool ShowsArchivedDay { get; set; }

    /// <summary>
    /// The rows of the list whose subtasks are shown, which the row asks and changes.
    /// </summary>
    [Parameter, EditorRequired]
    public required OpenSubtasks Open { get; set; }

    /// <summary>
    /// Raised after the row changed <see cref="Open"/>, so the list draws its rows again.
    /// </summary>
    [Parameter]
    public EventCallback OnOpenChanged { get; set; }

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
    /// Raised with the answer of the round box. The item is the list's, so the list takes the stored state from
    /// the answer; the row stays where it is for as long as the list is shown, so a wrong tick is easy to undo.
    /// </summary>
    [Parameter]
    public EventCallback<ItemDoneResult> OnTicked { get; set; }

    /// <summary>
    /// Raised after the row asked for a change of its item, so that the list reads it again: also when nothing
    /// was stored, since the row then shows what is no longer so. A tick does not raise it.
    /// </summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    [Parameter]
    public EventCallback OnDragEnter { get; set; }

    [Parameter]
    public EventCallback OnDrop { get; set; }

    /// <summary>
    /// Told why a row dropped on this one was not made its subtask.
    /// </summary>
    [Parameter]
    public EventCallback<string?> OnRefused { get; set; }

    private bool IsLit => IsSelected || IsDropTarget;

    // A click on the title opens the item. With Ctrl held, or Cmd on a Mac, it copies the item instead, written as
    // the bar above the list writes the selected ones.
    private Task OpenOrCopyAsync(MouseEventArgs args) => args.CtrlKey || args.MetaKey
        ? clipboard.CopyAndAnnounceAsync(ItemMarkdown.ToEntry(Item.Title, Item.Body, Item.IsDone), DisposalToken)
        : OnOpen.InvokeAsync();

    private async Task ToggleSubtasksAsync()
    {
        Open.Toggle(Item.Id);

        await OnOpenChanged.InvokeAsync();
    }

    private async Task ShowSubtasksAsync(int itemId)
    {
        Open.Show(itemId);

        await OnOpenChanged.InvokeAsync();
    }

    // A dragged subtask, or a dragged row, goes under this row's item, which then shows its subtasks, and the
    // list is told why when it could not; anything else that is dropped is a label, and the list's to deal with.
    // A row dropped on itself stays as it is.
    private async Task DropAsync()
    {
        if (subtaskDrag.DraggedId is not { } draggedId || !Item.CanChange || Item.IsArchived)
        {
            await OnDrop.InvokeAsync();

            return;
        }

        if (draggedId == Item.Id)
        {
            subtaskDrag.End();

            return;
        }

        if (await subtaskDrag.DropUnderAsync(Item.Id) is { } move && move.WhyNot() is { } reason)
        {
            await OnRefused.InvokeAsync(reason);

            return;
        }

        await OnRefused.InvokeAsync(null);
        await ShowSubtasksAsync(Item.Id);
    }

    private async Task ToggleArchivedAsync()
    {
        await itemService.SetArchivedAsync(Item.Id, !Item.IsArchived);
        await OnChanged.InvokeAsync();
    }

    private async Task SetInProjectAsync(ProjectSummary project, bool isIn)
    {
        await placementService.SetInProjectAsync(Item.Id, project.Id, isIn);
        await OnChanged.InvokeAsync();
    }

    private async Task SetLabelAsync(Label label, bool isOn)
    {
        await placementService.SetLabelAsync(Item.Id, label.Id, isOn);
        await OnChanged.InvokeAsync();
    }
}