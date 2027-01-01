namespace Mortar.Core;

/// <summary>
/// An item by its title alone, for a control that offers items to choose from, as the item's dialog offers those
/// an item can be made a subtask of.
/// </summary>
public sealed record ItemTitle(int Id, string Title);