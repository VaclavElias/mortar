namespace Mortar.Domain;

/// <summary>
/// A person who signs in to Mortar. Identified by Mortar's own id; external sign-ins are <see cref="UserLogin"/> rows.
/// </summary>
public class User
{
    public int Id { get; set; }

    public required string DisplayName { get; set; }

    public required string Email { get; set; }

    public string? AvatarUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    public UserSettings Settings { get; set; } = new();

    public List<UserLogin> Logins { get; } = [];

    public List<Project> Projects { get; } = [];
}