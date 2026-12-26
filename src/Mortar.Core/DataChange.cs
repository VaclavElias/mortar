namespace Mortar.Core;

/// <summary>
/// What of the signed-in user's data changed, the kind of a <see cref="ChangeNotice"/>.
/// </summary>
public enum DataChange
{
    /// <summary>
    /// A project was created, renamed, coloured or deleted, or the user joined one or left it.
    /// </summary>
    Projects,

    /// <summary>
    /// A card of the cards page was put in another place, or an arrangement was reset: the cards page sets
    /// its cards out again.
    /// </summary>
    CardsArranged,

    /// <summary>
    /// A view was created, renamed or deleted, or a project was put in one or taken out.
    /// </summary>
    Views,

    /// <summary>
    /// A label was created, renamed, coloured or deleted.
    /// </summary>
    Labels,

    /// <summary>
    /// An item was captured, which the notice names; an import says so of all it added and names none. A list
    /// or a card that should show the item brings it in.
    /// </summary>
    ItemCaptured,

    /// <summary>
    /// An item that exists changed or was deleted, and the notice names it: its text, its tick, a star, the
    /// archive, its projects or its labels. A page that shows the item reads it again and takes the answer in
    /// place, wherever the change was made, and what counts items counts again.
    /// </summary>
    Items
}