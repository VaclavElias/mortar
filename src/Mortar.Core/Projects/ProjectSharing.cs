namespace Mortar.Core;

/// <summary>
/// Who a project is shared with: the project with the signed-in user's role, its owner's name, its members with
/// their users, by name, and, for the owner alone, the invitations that still work, oldest first.
/// </summary>
public record ProjectSharing(ProjectSummary Project, string OwnerName, IReadOnlyList<ProjectMember> Members, IReadOnlyList<ProjectInvitation> Invitations);