namespace Mortar.Domain;

/// <summary>
/// A container of items with its own labels. Every user has one inbox project, which cannot be deleted.
/// </summary>
public class Project
{
    public const int NameMaxLength = 200;

    public int Id { get; set; }

    public int OwnerId { get; set; }

    public User? Owner { get; set; }

    public required string Name { get; set; }

    public bool IsInbox { get; set; }

    public Colour? Colour { get; set; }

    /// <summary>
    /// The project's place among its owner's projects, lowest first, as the cards page shows them.
    /// The inbox has 0 and is always first.
    /// </summary>
    public int Position { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<Label> Labels { get; } = [];

    public List<Item> Items { get; } = [];

    public List<View> Views { get; } = [];
}