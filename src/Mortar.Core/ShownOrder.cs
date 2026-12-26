namespace Mortar.Core;

/// <summary>
/// The order a page keeps its items in from one load to the next, so that nothing moves under the user's hand:
/// what is shown stays where it is, whatever the new load says of its order, and a ticked item does not sink
/// among the done ones while the page is open. What the load no longer has goes. An item that is new to the page
/// comes in where the load has it, after the nearest item before it there that the page shows, unless it is
/// held back.
/// </summary>
public static class ShownOrder
{
    /// <summary>
    /// The ids to show after a load, in their order.
    /// </summary>
    /// <param name="shown">The ids as the page shows them.</param>
    /// <param name="loaded">The ids as they were just read, in the order of a fresh page.</param>
    /// <param name="held">The ids that do not come in yet when the page does not show them.</param>
    public static List<int> Merge(IReadOnlyList<int> shown, IReadOnlyList<int> loaded, IReadOnlySet<int>? held = null)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(loaded);

        var loadedIds = loaded.ToHashSet();
        var kept = shown.Where(loadedIds.Contains).Distinct().ToList();
        var keptIds = kept.ToHashSet();

        // The newcomers, each list under the shown item they follow in the load; those before any shown item lead.
        var leading = new List<int>();
        var following = new Dictionary<int, List<int>>();
        var newcomers = leading;

        foreach (var id in loaded)
        {
            if (keptIds.Contains(id))
            {
                newcomers = following[id] = [];
            }
            else if (held?.Contains(id) != true)
            {
                newcomers.Add(id);
            }
        }

        var order = new List<int>(loaded.Count);
        order.AddRange(leading);

        foreach (var id in kept)
        {
            order.Add(id);
            order.AddRange(following[id]);
        }

        return order;
    }
}