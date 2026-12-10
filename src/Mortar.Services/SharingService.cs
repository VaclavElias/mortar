using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Mortar.Services;

/// <summary>
/// Shares a project: its owner makes an invitation, a link that works once and for a week, and whoever accepts
/// it becomes a member. The owner changes a member's role and takes a member out; a member leaves.
/// The inbox is never shared.
/// </summary>
public class SharingService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    private const int TokenBytes = 32;

    /// <summary>
    /// How long an invitation works.
    /// </summary>
    public static TimeSpan InvitationLifetime { get; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Returns who a project is shared with, or null when the project is gone, not the user's to see or the inbox.
    /// Every member sees the members; the invitations are the owner's alone.
    /// </summary>
    public async Task<ProjectSharing?> GetSharingAsync(int projectId, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var project = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .Include(project => project.Owner)
            .Include(project => project.Members)
            .ThenInclude(member => member.User)
            .SingleOrDefaultAsync(project => project.Id == projectId && !project.IsInbox, token);

        if (project is null) return null;

        Access.SetRoles([project], userId);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var invitations = project.Role != ProjectRole.Owner ? [] : await context.ProjectInvitations.AsNoTracking()
            .Where(invitation => invitation.ProjectId == projectId && invitation.ExpiresAt > now)
            .OrderBy(invitation => invitation.Id)
            .ToListAsync(token);

        return new ProjectSharing(project, [.. project.Members.OrderBy(member => member.User?.DisplayName).ThenBy(member => member.UserId)], invitations);
    }

    /// <summary>
    /// Makes an invitation to one of the user's own projects and returns its token, the secret part of the link.
    /// The token is not stored, so it cannot be shown again.
    /// </summary>
    public async Task<string> InviteAsync(int projectId, ProjectRole role, CancellationToken token = default)
    {
        ThrowIfNotAMembersRole(role);

        var userId = await currentUser.GetIdForCreatingAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var isOwn = await context.Projects.AnyAsync(project => project.Id == projectId && project.OwnerId == userId && !project.IsInbox, token);

        if (!isOwn)
        {
            throw new InvalidOperationException("Only the owner of a project invites somebody to it, and never to the inbox. Reload the page.");
        }

        var invitationToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        var now = timeProvider.GetUtcNow().UtcDateTime;

        context.ProjectInvitations.Add(new ProjectInvitation { ProjectId = projectId, TokenHash = Hash(invitationToken), Role = role, CreatedAt = now, ExpiresAt = now + InvitationLifetime });
        await context.SaveChangesAsync(token);

        return invitationToken;
    }

    /// <summary>
    /// Takes back an invitation to one of the user's own projects, so its link stops working.
    /// </summary>
    public async Task RevokeAsync(int invitationId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await context.ProjectInvitations
            .Where(invitation => invitation.Id == invitationId && invitation.Project!.OwnerId == userId)
            .ExecuteDeleteAsync(token);
    }

    /// <summary>
    /// Returns what the invitation of a token offers, or null when there is none that still works:
    /// it was accepted, taken back, or is past its time.
    /// </summary>
    public async Task<InvitationPreview?> GetInvitationAsync(string? invitationToken, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(invitationToken)) return null;

        var userId = await currentUser.GetIdAsync();
        var hash = Hash(invitationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.ProjectInvitations
            .Where(invitation => invitation.TokenHash == hash && invitation.ExpiresAt > now)
            .Select(invitation => new InvitationPreview(
                invitation.ProjectId,
                invitation.Project!.Name,
                invitation.Project.Owner!.DisplayName,
                invitation.Role,
                invitation.Project.OwnerId == userId || invitation.Project.Members.Any(member => member.UserId == userId)))
            .SingleOrDefaultAsync(token);
    }

    /// <summary>
    /// Accepts an invitation: the user becomes a member of its project, last among the user's cards, and the
    /// invitation is used up. Returns the project's id, or null when no invitation of that token still works
    /// and for a read-only user. Somebody who is in the project already gets its id and uses nothing up.
    /// </summary>
    public async Task<int?> AcceptAsync(string invitationToken, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(invitationToken);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return null;

        var hash = Hash(invitationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var invitation = await context.ProjectInvitations
            .Include(invitation => invitation.Project)
            .SingleOrDefaultAsync(invitation => invitation.TokenHash == hash && invitation.ExpiresAt > now, token);

        if (invitation?.Project is not { IsInbox: false } project) return null;

        var isIn = project.OwnerId == userId || await context.ProjectMembers.AnyAsync(member => member.ProjectId == project.Id && member.UserId == userId, token);

        if (isIn) return project.Id;

        var position = await Access.NextPositionAsync(context, userId, token);

        context.ProjectMembers.Add(new ProjectMember { ProjectId = project.Id, UserId = userId, Role = invitation.Role, Position = position, AddedAt = now });
        context.ProjectInvitations.Remove(invitation);

        try
        {
            await context.SaveChangesAsync(token);
        }
        catch (DbUpdateException)
        {
            // The invitation was accepted at the same moment, by somebody else or by a second click, and it works once.
            return null;
        }

        changes.Notify(DataChange.Projects);

        return project.Id;
    }

    /// <summary>
    /// Makes a member of one of the user's own projects an editor or a viewer.
    /// </summary>
    public async Task SetRoleAsync(int projectId, int memberId, ProjectRole role, CancellationToken token = default)
    {
        ThrowIfNotAMembersRole(role);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var member = await context.ProjectMembers
            .SingleOrDefaultAsync(member => member.ProjectId == projectId && member.UserId == memberId && member.Project!.OwnerId == userId, token);

        if (member is null) return;

        member.Role = role;
        await context.SaveChangesAsync(token);
    }

    /// <summary>
    /// Takes a member out of one of the user's own projects. What the member added stays: it is the owner's.
    /// </summary>
    public async Task RemoveAsync(int projectId, int memberId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var isOwn = await context.Projects.AnyAsync(project => project.Id == projectId && project.OwnerId == userId, token);

        if (isOwn) await RemoveMemberAsync(context, projectId, memberId, token);
    }

    /// <summary>
    /// Takes the user out of a project that is shared with the user. Its owner cannot leave it.
    /// </summary>
    public async Task LeaveAsync(int projectId, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        if (await RemoveMemberAsync(context, projectId, userId, token)) changes.Notify(DataChange.Projects);
    }

    // The project also leaves the views of whoever is not a member any more: a view shows only what its user sees.
    private static async Task<bool> RemoveMemberAsync(MortarDbContext context, int projectId, int memberId, CancellationToken token)
    {
        var member = await context.ProjectMembers.SingleOrDefaultAsync(member => member.ProjectId == projectId && member.UserId == memberId, token);

        if (member is null) return false;

        var views = await context.Views
            .Include(view => view.Projects.Where(project => project.Id == projectId))
            .Where(view => view.OwnerId == memberId && view.Projects.Any(project => project.Id == projectId))
            .ToListAsync(token);

        foreach (var view in views)
        {
            view.Projects.Clear();
        }

        context.ProjectMembers.Remove(member);
        await context.SaveChangesAsync(token);

        // The stars on what the member does not see any more go too, or they would be back with the next invitation.
        await context.ItemStars.OutOfSightOf(memberId).ExecuteDeleteAsync(token);

        return true;
    }

    private static byte[] Hash(string invitationToken) => SHA256.HashData(Encoding.UTF8.GetBytes(invitationToken));

    private static void ThrowIfNotAMembersRole(ProjectRole role)
    {
        if (role is not (ProjectRole.Editor or ProjectRole.Viewer))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "A member is an editor or a viewer.");
        }
    }
}