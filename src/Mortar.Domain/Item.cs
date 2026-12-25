namespace Mortar.Domain;

/// <summary>
/// One thing to do or keep. It lives once and belongs to one or more projects.
/// </summary>
public class Item
{
    public const int TitleMaxLength = 500;
    public const int BodyMaxLength = 100_000;

    public int Id { get; set; }

    /// <summary>
    /// The owner of every project that holds the item, whose inbox it goes back to when no other project does.
    /// </summary>
    public int OwnerId { get; set; }

    public User? Owner { get; set; }

    /// <summary>
    /// Who added the item: its owner, or a member of a shared project.
    /// </summary>
    public int CreatedById { get; set; }

    public User? CreatedBy { get; set; }

    public required string Title { get; set; }

    /// <summary>
    /// The item's text, as Markdown.
    /// </summary>
    public string Body { get; set; } = "";

    public bool IsDone { get; set; }

    /// <summary>
    /// Whether the signed-in user starred the item. It is not stored: it reads <see cref="Stars"/>, which a service
    /// loads with that user's star alone.
    /// </summary>
    public bool IsStarred => Stars.Count > 0;

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// A value the database changes with every write to the item's row. A change that must not overwrite one
    /// it has not seen reads it and writes only while it is still the same.
    /// </summary>
    public byte[] Version { get; set; } = [];

    public List<Project> Projects { get; } = [];

    public List<Label> Labels { get; } = [];

    /// <summary>
    /// The stars users gave the item, one each.
    /// </summary>
    public List<ItemStar> Stars { get; } = [];
}