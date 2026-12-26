namespace Mortar.Core;

/// <summary>
/// Says, within one user's circuit, that the user's data changed, and what of it (<see cref="ChangeNotice"/>): a
/// service notifies after it stored a change, and a component that shows what changed listens, reads it again and
/// takes the answer in place. It is raised from the service's code, so a component goes back through its renderer
/// (<c>InvokeAsync</c>) before it touches its state.
/// </summary>
public sealed class ChangeNotifier
{
    public event Action<ChangeNotice>? Changed;

    /// <summary>
    /// Says a change that is not of particular items.
    /// </summary>
    internal void Notify(DataChange kind) => Notify(new ChangeNotice(kind));

    internal void Notify(ChangeNotice notice) => Changed?.Invoke(notice);
}