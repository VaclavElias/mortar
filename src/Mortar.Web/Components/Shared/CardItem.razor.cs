using Microsoft.AspNetCore.Components.Web;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item on a <see cref="ProjectCard"/>, ticked, archived, opened and dragged from here. The item is the
/// board's (<see cref="Board"/>): a tick's answer goes to the page, which takes it in for every card. What the user
/// may do to the item, tick and archive it, is the item's to say; dragging it out and labelling it are the card's.
/// </summary>
public partial class CardItem(ItemService itemService, LabelDrag labelDrag, Clipboard clipboard, SubtaskDrag subtaskDrag) : CancellableComponent
{
    [Parameter, EditorRequired]
    public required BoardItem Item { get; set; }

    /// <summary>
    /// The items of the card, of which a subtask of this one is offered those it can go under.
    /// </summary>
    [Parameter]
    public IReadOnlyList<BoardItem> Items { get; set; } = [];

    /// <summary>
    /// The card that shows the item, whose project's labels the item shows here.
    /// </summary>
    [Parameter, EditorRequired]
    public required BoardCard Card { get; set; }

    /// <summary>
    /// How the item shows its labels.
    /// </summary>
    [Parameter]
    public CardLabelDisplay Labels { get; set; }

    /// <summary>
    /// The items of the card whose subtasks are shown, which the item asks and changes.
    /// </summary>
    [Parameter, EditorRequired]
    public required OpenSubtasks Open { get; set; }

    /// <summary>
    /// Raised after the item changed <see cref="Open"/>, so the card draws its items again.
    /// </summary>
    [Parameter]
    public EventCallback OnOpenChanged { get; set; }

    /// <summary>
    /// What is dragged on the page, shared by its cards.
    /// </summary>
    [Parameter, EditorRequired]
    public required CardDrag Drag { get; set; }

    /// <summary>
    /// Raised after the item changed <see cref="Drag"/>, so the page draws every card again.
    /// </summary>
    [Parameter]
    public EventCallback OnDragChanged { get; set; }

    /// <summary>
    /// Raised with the item's id when its title is pressed.
    /// </summary>
    [Parameter]
    public EventCallback<int> OnOpen { get; set; }

    /// <summary>
    /// Raised with the answer to a tick, which the page takes in for every card that shows the item.
    /// </summary>
    [Parameter]
    public EventCallback<ItemDoneResult> OnTicked { get; set; }

    /// <summary>
    /// Raised after the item was archived, so the page loads the cards again.
    /// </summary>
    [Parameter]
    public EventCallback OnArchived { get; set; }

    private async Task ChangeDragAsync(Action change)
    {
        change();

        await OnDragChanged.InvokeAsync();
    }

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

    // A dragged subtask goes under this item, which then shows its subtasks; anything else that is dropped here
    // is a label from the sidebar.
    private async Task DropAsync()
    {
        if (subtaskDrag.DraggedId is null || !Item.CanChange)
        {
            await labelDrag.DropAsync(Item.Id, Card.ProjectId);

            return;
        }

        await subtaskDrag.DropUnderAsync(Item.Id);
        await ShowSubtasksAsync(Item.Id);
    }

    private async Task ArchiveAsync()
    {
        await itemService.SetArchivedAsync(Item.Id, true);
        await OnArchived.InvokeAsync();
    }

    // A click on the title opens the item. With Ctrl held, or Cmd on a Mac, it copies the item instead, written as
    // a list's bar writes the selected ones.
    private Task OpenOrCopyAsync(MouseEventArgs args) => args.CtrlKey || args.MetaKey
        ? clipboard.CopyAndAnnounceAsync(ItemMarkdown.ToEntry(Item.Title, Item.Body, Item.IsDone), DisposalToken)
        : OnOpen.InvokeAsync(Item.Id);

    private async Task OpenOnKeyAsync(KeyboardEventArgs args)
    {
        if (args.Key is "Enter" or " ") await OnOpen.InvokeAsync(Item.Id);
    }
}