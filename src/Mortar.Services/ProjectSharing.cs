namespace Mortar.Services;

/// <summary>
/// Who a project is shared with: the project with the signed-in user's role and its owner, its members with
/// their users, by name, and, for the owner alone, the invitations that still work, oldest first.
/// </summary>
public record ProjectSharing(Project Project, IReadOnlyList<ProjectMember> Members, IReadOnlyList<ProjectInvitation> Invitations);