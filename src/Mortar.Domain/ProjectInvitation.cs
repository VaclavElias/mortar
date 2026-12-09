namespace Mortar.Domain;

/// <summary>
/// A link that makes whoever accepts it a member of a project. It works once and until <see cref="ExpiresAt"/>;
/// one that is accepted or taken back is deleted.
/// </summary>
public class ProjectInvitation
{
    public int Id { get; set; }

    public int ProjectId { get; set; }

    public Project? Project { get; set; }

    /// <summary>
    /// The SHA-256 hash of the link's token. The token itself is shown once, when the invitation is made, and never stored.
    /// </summary>
    public required byte[] TokenHash { get; set; }

    /// <summary>
    /// <see cref="ProjectRole.Editor"/> or <see cref="ProjectRole.Viewer"/>.
    /// </summary>
    public ProjectRole Role { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}