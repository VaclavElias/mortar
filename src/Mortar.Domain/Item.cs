namespace Mortar.Domain;

/// <summary>
/// One thing to do or keep. It lives once and belongs to one or more projects. An item can have subtasks, which
/// are items too, with a parent and in no project: a title and a tick under the item they belong to.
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

    /// <summary>
    /// The item this one is a subtask of, or null on an item of its own. A subtask's parent has no parent and
    /// the same owner, which the database's key holds it to.
    /// </summary>
    public int? ParentId { get; set; }

    public Item? Parent { get; set; }

    /// <summary>
    /// A subtask's place under its parent, from the top; two with the same one go by their ids.
    /// </summary>
    public int Position { get; set; }

    /// <summary>
    /// The item's subtasks. Nothing deletes them with the item in the database: whoever deletes an item
    /// deletes them with it.
    /// </summary>
    public List<Item> Subtasks { get; } = [];
}