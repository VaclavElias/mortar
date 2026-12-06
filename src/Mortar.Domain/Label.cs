namespace Mortar.Domain;

/// <summary>
/// A tag that belongs to one project and can be put on that project's items.
/// </summary>
public class Label
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }

    public int ProjectId { get; set; }

    public Project? Project { get; set; }

    public required string Name { get; set; }

    public required Colour Colour { get; set; }

    public List<Item> Items { get; } = [];
}