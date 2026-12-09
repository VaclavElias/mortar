namespace Mortar.Domain;

/// <summary>
/// A user a project is shared with, and as what. The project's owner has no such row.
/// </summary>
public class ProjectMember
{
    public int ProjectId { get; set; }

    public Project? Project { get; set; }

    public int UserId { get; set; }

    public User? User { get; set; }

    /// <summary>
    /// <see cref="ProjectRole.Editor"/> or <see cref="ProjectRole.Viewer"/>.
    /// </summary>
    public ProjectRole Role { get; set; }

    /// <summary>
    /// The project's place among this member's cards, as <see cref="Project.Position"/> is its place among the owner's.
    /// </summary>
    public int Position { get; set; }

    public DateTime AddedAt { get; set; }
}