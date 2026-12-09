namespace Mortar.Services;

/// <summary>
/// What somebody who holds an invitation's link is told before accepting it. <see cref="IsMember"/> says that
/// the signed-in user is in the project already, as its owner or a member, so there is nothing to accept.
/// </summary>
public record InvitationPreview(int ProjectId, string ProjectName, string OwnerName, ProjectRole Role, bool IsMember);