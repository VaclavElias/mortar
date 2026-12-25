namespace Mortar.Services;

/// <summary>
/// Deletes what the signed-in user has in Mortar: everything the user made, or the account with it.
/// Neither can be undone.
/// </summary>
public class AccountService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes)
{
    /// <summary>
    /// Deletes everything the user made: the items, the projects with their labels, members and invitations,
    /// the views and the user's stars. What stays is the account with its settings, an empty inbox with the
    /// default labels, and the user's place in the projects of others, with what the user added to them:
    /// that is their owner's.
    /// </summary>
    public async Task DeleteDataAsync(CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        await UserData.DeleteAsync(context, [userId], withInbox: false, token);

        var inbox = await context.Projects.Include(project => project.Labels).SingleAsync(project => project.OwnerId == userId && project.IsInbox, token);
        context.Labels.RemoveRange(inbox.Labels);
        context.Labels.AddRange(DefaultLabels.Create().Select(label => WithProject(label, inbox.Id)));

        // The view the cards page remembered is gone with the others.
        var user = await context.Users.SingleAsync(user => user.Id == userId, token);
        user.Settings.CardsViewId = null;

        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        changes.Notify(DataChange.Projects);
    }

    /// <summary>
    /// Deletes the user's account with everything in it and says whether it did: a read-only user keeps theirs.
    /// The projects the user shared are gone for their members too; what the user added to the projects of
    /// others stays, as their owner's. The cookie is still the browser's: the next request finds no user behind
    /// it and signs the browser out.
    /// </summary>
    public async Task<bool> DeleteAccountAsync(CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return false;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        await UserData.DeleteUsersAsync(context, [userId], token);
        await transaction.CommitAsync(token);

        return true;
    }

    private static Label WithProject(Label label, int projectId)
    {
        label.ProjectId = projectId;

        return label;
    }
}