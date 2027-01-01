namespace Mortar.Web.Components.Shared;

/// <summary>
/// The items of a list or of a card whose subtasks are shown, which is the list's or the card's to know and is
/// forgotten with the page. An item that has no subtasks is opened too, to show the box that adds one.
/// </summary>
public sealed class OpenSubtasks
{
    private readonly HashSet<int> _open = [];

    public bool IsOpen(int itemId) => _open.Contains(itemId);

    public void Show(int itemId) => _open.Add(itemId);

    public void Toggle(int itemId)
    {
        if (!_open.Remove(itemId)) _open.Add(itemId);
    }

    /// <summary>
    /// Whether every one of the items is open, which the control that opens them all shows.
    /// </summary>
    public bool AreAllOpen(IEnumerable<int> itemIds) => itemIds.All(_open.Contains);

    /// <summary>
    /// Opens every one of the items, or closes them all when they are all open.
    /// </summary>
    public void ToggleAll(IReadOnlyCollection<int> itemIds) => SetAll(itemIds, !AreAllOpen(itemIds));

    /// <summary>
    /// Shows the subtasks of all the given items, or hides them.
    /// </summary>
    public void SetAll(IEnumerable<int> itemIds, bool isOpen)
    {
        if (isOpen)
        {
            _open.UnionWith(itemIds);
        }
        else
        {
            _open.ExceptWith(itemIds);
        }
    }
}