namespace Mortar.Services;

/// <summary>
/// The cards a view shows and what is stored of where they go, read in one way for the board and for a move
/// (<see cref="BoardQueries"/>, <see cref="CardArrangementService"/>): a move is applied to the cards as the
/// page shows them.
/// </summary>
internal static class ShownCards
{
    /// <summary>
    /// The projects the view shows of those the user sees, each with the user's own membership: every project
    /// with no view, and with one the inbox and the view's projects. They come in the order they came to the
    /// user, the inbox first: an own project when it was made and a shared one when the user joined it, so
    /// that a card which is new to the user is the last and moves no other.
    /// </summary>
    internal static async Task<List<Project>> ReadProjectsAsync(MortarDbContext context, int userId, int? viewId, CancellationToken token)
    {
        var projects = await context.Projects.AsNoTracking()
            .VisibleTo(userId)
            .Where(project => viewId == null || project.IsInbox || project.Views.Any(view => view.Id == viewId && view.OwnerId == userId))
            .WithMembershipOf(userId)
            .ToListAsync(token);

        return projects
            .OrderByDescending(project => project.IsInbox)
            .ThenBy(project => CameToUser(project, userId))
            .ThenBy(project => project.Id)
            .ToList();
    }

    /// <summary>
    /// The user's arrangements that say where a view's cards go: the view's own, and those of all the cards
    /// with the default order, which a view with none of its own starts from.
    /// </summary>
    internal static IQueryable<CardArrangement> OfView(this IQueryable<CardArrangement> arrangements, int userId, int? viewId) =>
        arrangements.Where(arrangement => arrangement.UserId == userId && (arrangement.ViewId == null || arrangement.ViewId == viewId));

    private static DateTime CameToUser(Project project, int userId) =>
        project.OwnerId == userId ? project.CreatedAt : project.Members.Find(member => member.UserId == userId)?.AddedAt ?? project.CreatedAt;
}