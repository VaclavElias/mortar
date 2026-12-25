namespace Mortar.Services;

/// <summary>
/// Says, within one user's circuit, that the user's data changed: a service notifies after it stored a change,
/// and a component that shows what changed listens and loads again. It is raised from the service's code,
/// so a component goes back through its renderer (<c>InvokeAsync</c>) before it touches its state.
/// </summary>
public sealed class ChangeNotifier
{
    public event Action<DataChange>? Changed;

    /// <summary>
    /// Says that an item was changed in a dialog of the shell's, which the page under it knows nothing of
    /// (<see cref="DataChange.ItemsElsewhere"/>). Every other change is said by the service that stored it.
    /// </summary>
    public void NotifyItemsElsewhere() => Notify(DataChange.ItemsElsewhere);

    internal void Notify(DataChange change) => Changed?.Invoke(change);
}