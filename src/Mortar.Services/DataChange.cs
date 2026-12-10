namespace Mortar.Services;

/// <summary>
/// What of the signed-in user's data changed, as <see cref="ChangeNotifier"/> says it.
/// </summary>
public enum DataChange
{
    /// <summary>
    /// A project was created, renamed, coloured, moved or deleted, or the user joined one or left it.
    /// </summary>
    Projects,

    /// <summary>
    /// A view was created, renamed or deleted, or a project was put in one or taken out.
    /// </summary>
    Views,

    /// <summary>
    /// A label was created, renamed, coloured or deleted.
    /// </summary>
    Labels,

    /// <summary>
    /// An item was captured: a list that should show it loads again.
    /// </summary>
    ItemCaptured,

    /// <summary>
    /// An item that exists changed. Whoever changed it draws the change itself, so a list does not load again
    /// for this and a ticked item keeps its place; what counts items does.
    /// </summary>
    Items
}