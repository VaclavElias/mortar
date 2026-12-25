namespace Mortar.Services;

/// <summary>
/// Deletes what users own. Items, views and projects do not go with their owner in the database,
/// so they are deleted here, in the order the foreign keys ask for. The caller holds the transaction.
/// </summary>
internal static class UserData
{
    /// <summary>
    /// Deletes the users' items, views and projects, with the labels, members and invitations of those projects,
    /// where the users put their cards, and the stars the users gave. The inbox stays unless
    /// <paramref name="withInbox"/> says otherwise.
    /// </summary>
    internal static async Task DeleteAsync(MortarDbContext context, IReadOnlyCollection<int> userIds, bool withInbox, CancellationToken token)
    {
        await context.Items.Where(item => userIds.Contains(item.OwnerId)).ExecuteDeleteAsync(token);

        // A view takes its arrangements with it; those of all the cards and the default order go here.
        await context.CardArrangements.Where(arrangement => userIds.Contains(arrangement.UserId)).ExecuteDeleteAsync(token);
        await context.Views.Where(view => userIds.Contains(view.OwnerId)).ExecuteDeleteAsync(token);
        await context.Projects.Where(project => userIds.Contains(project.OwnerId) && (withInbox || !project.IsInbox)).ExecuteDeleteAsync(token);
        await context.ItemStars.Where(star => userIds.Contains(star.UserId)).ExecuteDeleteAsync(token);
    }

    /// <summary>
    /// Deletes the users with everything they own; their logins and their memberships go with them.
    /// </summary>
    internal static async Task DeleteUsersAsync(MortarDbContext context, IReadOnlyCollection<int> userIds, CancellationToken token)
    {
        await DeleteAsync(context, userIds, withInbox: true, token);

        // What a user added to somebody else's project is that project's owner's and stays. It says from now on
        // that its owner added it: the column must name a user, and the one it named is going.
        await context.Items
            .Where(item => userIds.Contains(item.CreatedById))
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.CreatedById, item => item.OwnerId), token);

        await context.Users.Where(user => userIds.Contains(user.Id)).ExecuteDeleteAsync(token);
    }
}