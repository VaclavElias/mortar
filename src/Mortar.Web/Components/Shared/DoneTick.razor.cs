namespace Mortar.Web.Components.Shared;

/// <summary>
/// The tick box of an item. It asks the service to mark the item done or not done and hands the answer on
/// (<see cref="OnTicked"/>): the stored state goes where the item is shown, so the box follows it. Where the
/// answer says nothing of what is stored, to the demo's user or of an item that is gone, the box is drawn again
/// as the item was.
/// </summary>
public partial class DoneTick(ItemService itemService) : CancellableComponent
{
    private int _redraws;

    [Parameter, EditorRequired]
    public int ItemId { get; set; }

    [Parameter]
    public bool IsDone { get; set; }

    /// <summary>
    /// Whether the user may tick the item; the box is disabled for one who may only look.
    /// </summary>
    [Parameter]
    public bool CanChange { get; set; } = true;

    /// <summary>
    /// What a screen reader says of the box, "Done: " and the item's title where several are in sight.
    /// </summary>
    [Parameter]
    public string Label { get; set; } = "Done";

    /// <summary>
    /// The letter that presses the box while its row has the focus (shortcuts.js).
    /// </summary>
    [Parameter]
    public string? DataKey { get; set; }

    /// <summary>
    /// The classes that show the box or leave it out, as on a narrow screen in a list's row.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Raised with the service's answer, whatever it is.
    /// </summary>
    [Parameter]
    public EventCallback<ItemDoneResult> OnTicked { get; set; }

    // What is asked for is what the box shows now, so a second press before the first one's answer is asked for too.
    private async Task ToggleAsync(ChangeEventArgs args)
    {
        var result = await itemService.SetDoneAsync(ItemId, args.Value is true);

        // The browser has drawn the tick already, and Blazor does not untick a box whose value it believes unchanged:
        // a new key draws the box again.
        if (result.IsDone is null) _redraws++;

        await OnTicked.InvokeAsync(result);
    }
}