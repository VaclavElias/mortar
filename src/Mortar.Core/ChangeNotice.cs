namespace Mortar.Core;

/// <summary>
/// What <see cref="ChangeNotifier"/> says of a change: its kind, the items it touched, and whether it was made
/// somewhere else than in the window that hears of it.
/// </summary>
/// <param name="Kind">What of the user's data changed.</param>
public sealed record ChangeNotice(DataChange Kind)
{
    /// <summary>
    /// The items the change touched: those captured, changed or deleted. It is empty where the change is not of
    /// particular items, and where it is of too many to name, as an import's: any item may have changed then
    /// (<see cref="MayConcern"/>).
    /// </summary>
    public IReadOnlyCollection<int> ItemIds { get; init; } = [];

    /// <summary>
    /// Whether the change was made elsewhere, in another window, by somebody else or by a job, and not by what
    /// the user just did here. A page shows at once what the user did; what comes from elsewhere while the user
    /// is typing or dragging there waits, so that nothing moves under the hand. <see cref="ChangeRelay"/> says so
    /// of what the user changed in another window; what somebody else changed is not told yet.
    /// </summary>
    public bool IsFromElsewhere { get; init; }

    /// <summary>
    /// Whether the change may be of this item: it names the item, or it names none.
    /// </summary>
    public bool MayConcern(int itemId) => ItemIds.Count == 0 || ItemIds.Contains(itemId);
}