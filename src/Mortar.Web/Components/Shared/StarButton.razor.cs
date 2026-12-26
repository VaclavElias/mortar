namespace Mortar.Web.Components.Shared;

/// <summary>
/// The star of an item. It asks the service to star the item for the signed-in user, or to take the star off, and
/// says so with <see cref="OnStarred"/>: whoever shows the item reads it again, and the star follows what is stored.
/// </summary>
public partial class StarButton(ItemService itemService) : CancellableComponent
{
    [Parameter, EditorRequired]
    public int ItemId { get; set; }

    [Parameter]
    public bool IsStarred { get; set; }

    /// <summary>
    /// What a screen reader says of the button, "Star: " and the item's title where several are in sight.
    /// </summary>
    [Parameter]
    public string Label { get; set; } = "Star";

    /// <summary>
    /// The letter that presses the button while its row has the focus (shortcuts.js).
    /// </summary>
    [Parameter]
    public string? DataKey { get; set; }

    /// <summary>
    /// Raised once the service has answered, whatever it said.
    /// </summary>
    [Parameter]
    public EventCallback OnStarred { get; set; }

    private async Task ToggleAsync()
    {
        await itemService.SetStarredAsync(ItemId, !IsStarred);
        await OnStarred.InvokeAsync();
    }
}