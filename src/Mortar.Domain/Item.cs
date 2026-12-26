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

    /// <summary>
    /// When the item was marked done, or null while it is not. It is set as the item is ticked and cleared as
    /// the tick is taken off; ticking an item that is done already leaves it as it is.
    /// </summary>
    public DateTime? DoneAt { get; set; }

    /// <summary>
    /// When the item was archived, or null while it is not: the archive lists the last archived first.
    /// </summary>
    public DateTime? ArchivedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// A value the database changes with every write to the item's row. A change that must not overwrite one
    /// it has not seen reads it and writes only while it is still the same.
    /// </summary>
    public byte[] Version { get; set; } = [];

    /// <summary>
    /// Where the item is: a place in each project that holds it, with the labels put on it there. An item in
    /// no other project is in its owner's inbox.
    /// </summary>
    public List<ItemProject> Placements { get; } = [];

    /// <summary>
    /// The stars users gave the item, one each.
    /// </summary>
    public List<ItemStar> Stars { get; } = [];
}