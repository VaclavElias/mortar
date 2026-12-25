namespace Mortar.Services;

/// <summary>
/// A label on an item, as a card shows it: its name and its colour.
/// </summary>
public sealed record BoardLabel(int Id, string Name, Colour Colour);