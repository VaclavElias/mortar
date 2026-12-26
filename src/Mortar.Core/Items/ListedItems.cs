namespace Mortar.Core;

/// <summary>
/// The items a list shows, from one load to the next. The first load is shown as it comes. Every later one is
/// taken in place (<see cref="ShownOrder"/>): a row stays where it is and shows what is stored now, a row whose
/// item the list no longer has goes, and an item that is new to the list comes in where the load has it, unless
/// it is held back.
/// </summary>
public sealed class ListedItems
{
    private List<ItemSummary> _items = [];

    /// <summary>
    /// Whether anything was loaded yet; until then the list has nothing to say, not even that it is empty.
    /// </summary>
    public bool IsLoaded { get; private set; }

    /// <summary>
    /// The rows, in the order they are shown in.
    /// </summary>
    public IReadOnlyList<ItemSummary> Items => _items;

    /// <summary>
    /// How many items of the last load are held back and not shown.
    /// </summary>
    public int WaitingCount { get; private set; }

    /// <summary>
    /// Takes in a load of the list.
    /// </summary>
    /// <param name="loaded">The items as they were just read, in the order of a fresh page.</param>
    /// <param name="held">
    /// The items that do not come in yet when the list does not show them. The first load holds nothing back.
    /// </param>
    public void Take(IReadOnlyList<ItemSummary> loaded, IReadOnlySet<int>? held = null)
    {
        ArgumentNullException.ThrowIfNull(loaded);

        var byId = loaded.ToDictionary(item => item.Id);
        var order = ShownOrder.Merge(_items.ConvertAll(item => item.Id), loaded.Select(item => item.Id).ToList(), IsLoaded ? held : null);

        _items = order.ConvertAll(id => byId[id]);
        WaitingCount = byId.Count - _items.Count;
        IsLoaded = true;
    }

    /// <summary>
    /// Takes in how a tick ended, before the list is next loaded: the row is done as the answer says it is
    /// stored. Says whether that changed anything: an answer that says nothing of what is stored, one for an item
    /// the list does not show and one that was taken in already change nothing.
    /// </summary>
    public bool Apply(ItemDoneResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsDone is not { } isDone) return false;

        var index = _items.FindIndex(item => item.Id == result.ItemId);

        if (index < 0 || _items[index].IsDone == isDone) return false;

        _items[index] = _items[index] with { IsDone = isDone };

        return true;
    }
}