namespace Mortar.Services;

/// <summary>
/// An item as the cards page holds it: once, however many cards show it, with what every one of them says of it.
/// </summary>
/// <param name="Id">The item's id, by which a card finds it.</param>
/// <param name="Title">The title.</param>
/// <param name="Body">The notes, as Markdown.</param>
/// <param name="IsDone">Whether the item is ticked.</param>
/// <param name="CanChange">
/// Whether the signed-in user may change the item itself, tick it or archive it: its owner may, and an editor of any
/// project that holds it. What the user may do in one project is the card's to say (<see cref="BoardCard.CanEdit"/>).
/// </param>
public sealed record BoardItem(int Id, string Title, string Body, bool IsDone, bool CanChange);