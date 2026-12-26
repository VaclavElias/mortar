namespace Mortar.Core;

/// <summary>
/// Says, within one user's circuit, that the user's data changed, and what of it (<see cref="ChangeNotice"/>): a
/// service notifies after it stored a change, and a component that shows what changed listens, reads it again and
/// takes the answer in place. It is raised from the service's code, so a component goes back through its renderer
/// (<c>InvokeAsync</c>) before it touches its state. What the user changed in another window is said here too,
/// as a change from elsewhere, once the circuit has joined the <see cref="ChangeRelay"/>.
/// </summary>
public sealed class ChangeNotifier
{
    public event Action<ChangeNotice>? Changed;

    /// <summary>
    /// Says that anything may have changed without this window having been told, as what another copy of the app
    /// stored is (<see cref="DataChange.Anything"/>): a component calls it for the user who asks to see what is
    /// stored now. It is a change from elsewhere, so the user's other windows are not told to read again too.
    /// </summary>
    public void Refresh() => Notify(new ChangeNotice(DataChange.Anything) { IsFromElsewhere = true });

    /// <summary>
    /// Says a change that is not of particular items.
    /// </summary>
    internal void Notify(DataChange kind) => Notify(new ChangeNotice(kind));

    internal void Notify(ChangeNotice notice) => Changed?.Invoke(notice);
}