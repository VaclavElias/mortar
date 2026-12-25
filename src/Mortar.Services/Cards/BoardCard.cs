namespace Mortar.Services;

/// <summary>
/// A project as a card of the cards page: what its header shows, what the signed-in user may do in the project,
/// the ids of its items in the card's order, and the labels of this project on each of them. The items themselves
/// are the board's (<see cref="Board.ItemsOn"/>), since one item can be on several cards.
/// </summary>
public sealed record BoardCard
{
    public required int ProjectId { get; init; }

    public required string Name { get; init; }

    public bool IsInbox { get; init; }

    public Colour? Colour { get; init; }

    /// <summary>
    /// What the signed-in user is in the project.
    /// </summary>
    public ProjectRole Role { get; init; }

    /// <summary>
    /// The items on the card that are not archived: the open ones first and the done ones below, each group newest first.
    /// </summary>
    public IReadOnlyList<int> ItemIds { get; init; } = [];

    /// <summary>
    /// The labels of this project that are on its items, by the item's id. An item with none is missing.
    /// </summary>
    public IReadOnlyDictionary<int, IReadOnlyList<BoardLabel>> Labels { get; init; } = new Dictionary<int, IReadOnlyList<BoardLabel>>();

    /// <summary>
    /// Whether the user may add an item to the project, take one out and label one there.
    /// </summary>
    public bool CanEdit => Role >= ProjectRole.Editor;

    /// <summary>
    /// The labels this project put on an item, by name. A label the item carries from another project is that card's to show.
    /// </summary>
    public IReadOnlyList<BoardLabel> LabelsOf(int itemId) => Labels.GetValueOrDefault(itemId) ?? [];
}