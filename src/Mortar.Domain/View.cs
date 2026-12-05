namespace Mortar.Domain;

/// <summary>
/// A named set of a user's projects, such as "Home" or "Work", shown together on the cards page.
/// </summary>
public class View
{
    public const int NameMaxLength = 100;

    public int Id { get; set; }

    public int OwnerId { get; set; }

    public User? Owner { get; set; }

    public required string Name { get; set; }

    public List<Project> Projects { get; } = [];
}