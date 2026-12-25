namespace Mortar.Core;

/// <summary>
/// A label on an item, as a row, a card and the item's dialog show it: the project it belongs to, its name and its colour.
/// </summary>
public sealed record ItemLabel(int Id, int ProjectId, string Name, Colour Colour);