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

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// The users the project is shared with.
    /// </summary>
    public List<ProjectMember> Members { get; } = [];

    public List<Label> Labels { get; } = [];

    /// <summary>
    /// The items the project holds, a place each.
    /// </summary>
    public List<ItemProject> Placements { get; } = [];

    public List<View> Views { get; } = [];
}