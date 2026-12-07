namespace Mortar.Web.Components.Shared;

/// <summary>
/// The label name that is being dragged out of the sidebar, for the circuit: the sidebar says when a drag starts
/// and ends, and a list or a card that an item is dropped on asks here what was dragged. The browser's own drag
/// data is not needed. A label chip above a list is dragged within its list and does not come through here.
/// </summary>
public sealed class LabelDrag(ItemService itemService)
{
    // A name whose labels differ in colour has none to hand on, and a label made from it takes the colour of a new label.
    private const Colour ColourOfANewLabel = Colour.Slate;

    private LabelName? _label;
    private int? _overItemId;

    /// <summary>
    /// Raised once when a drag is over: after the label is stored when it was dropped on an item, or as the drag ends
    /// when it was dropped nowhere. A component that shows items loads them again, or draws the lit one plain.
    /// </summary>
    public event Action? Ended;

    public bool IsDragging => _label is not null;

    public void Start(LabelName label) => _label = label;

    // The browser ends a drag after the drop, and a drop has said so already.
    public void End()
    {
        if (_label is null) return;

        _label = null;
        _overItemId = null;

        Ended?.Invoke();
    }

    /// <summary>
    /// The dragged label is over an item now. Nothing is remembered while no label is dragged.
    /// </summary>
    public void Enter(int itemId)
    {
        if (_label is not null) _overItemId = itemId;
    }

    public bool IsOver(int itemId) => _overItemId == itemId;

    /// <summary>
    /// Puts the dragged label on the item it was dropped on and says whether there was one: of the given project
    /// when the item is shown under one, as on a card. See <see cref="ItemService.AddLabelByNameAsync"/>.
    /// </summary>
    public async Task<bool> DropAsync(int itemId, int? projectId, CancellationToken token = default)
    {
        if (_label is not { } label) return false;

        _label = null;
        _overItemId = null;

        await itemService.AddLabelByNameAsync(itemId, label.Name, label.Colour ?? ColourOfANewLabel, projectId, token);
        Ended?.Invoke();

        return true;
    }
}