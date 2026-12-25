namespace Mortar.Domain;

/// <summary>
/// An item's place in a project: that the item is there, and the labels put on it there.
/// </summary>
public class ItemProject
{
    public int ItemId { get; set; }

    public Item? Item { get; set; }

    public int ProjectId { get; set; }

    public Project? Project { get; set; }

    /// <summary>
    /// The owner of the item and of the project. The database holds the placement to both by it, so an item
    /// is only in its owner's projects.
    /// </summary>
    public int OwnerId { get; set; }

    /// <summary>
    /// The project's labels that are on the item here. They go with the placement.
    /// </summary>
    public List<ItemProjectLabel> Labels { get; } = [];
}