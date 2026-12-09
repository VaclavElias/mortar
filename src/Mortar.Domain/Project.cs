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

    /// <summary>
    /// What the signed-in user may do in the project. It is not stored: the service that loads a project sets it,
    /// and a project nobody set it for has the least role.
    /// </summary>
    public ProjectRole Role { get; set; }

    /// <summary>
    /// Says whether the signed-in user may add and change the project's items and labels.
    /// </summary>
    public bool CanEdit => Role >= ProjectRole.Editor;

    /// <summary>
    /// Says whether the signed-in user may put the item in this project: an item stays among its owner's projects.
    /// </summary>
    public bool CanHold(Item item) => CanEdit && OwnerId == item.OwnerId;

    /// <summary>
    /// The users the project is shared with. A service loads only the signed-in user's own row.
    /// </summary>
    public List<ProjectMember> Members { get; } = [];

    public List<Label> Labels { get; } = [];

    public List<Item> Items { get; } = [];

    public List<View> Views { get; } = [];
}