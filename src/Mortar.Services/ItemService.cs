using Microsoft.EntityFrameworkCore;
using Mortar.Domain;
using Mortar.Infrastructure;

namespace Mortar.Services;

/// <summary>
/// Captures, lists and changes the signed-in user's items. Every query filters on the owner.
/// </summary>
public class ItemService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, TimeProvider timeProvider)
{
    /// <summary>
    /// Adds an item with the given title to the user's inbox.
    /// </summary>
    public async Task<Item> CaptureAsync(string title, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(title);

        var trimmedTitle = title.Trim();

        if (trimmedTitle.Length is 0 or > Item.TitleMaxLength)
        {
            throw new ArgumentException($"A title has between 1 and {Item.TitleMaxLength} characters.", nameof(title));
        }

        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);
        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == userId && project.IsInbox, token);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var item = new Item { OwnerId = userId, Title = trimmedTitle, CreatedAt = now, UpdatedAt = now };
        item.Projects.Add(inbox);

        context.Items.Add(item);
        await context.SaveChangesAsync(token);

        return item;
    }

    /// <summary>
    /// Returns the items in the inbox that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetInboxAsync(CancellationToken token = default) =>
        ListAsync(items => items.Where(item => !item.IsArchived && item.Projects.Any(project => project.IsInbox)), token);

    /// <summary>
    /// Returns the starred items of every project that are not archived, newest first.
    /// </summary>
    public Task<List<Item>> GetStarredAsync(CancellationToken token = default) =>
        ListAsync(items => items.Where(item => item.IsStarred && !item.IsArchived), token);

    /// <summary>
    /// Returns the archived items of every project, newest first.
    /// </summary>
    public Task<List<Item>> GetArchiveAsync(CancellationToken token = default) =>
        ListAsync(items => items.Where(item => item.IsArchived), token);

    public Task SetDoneAsync(int itemId, bool isDone, CancellationToken token = default) =>
        ChangeAsync(itemId, item => item.IsDone = isDone, token);

    public Task SetStarredAsync(int itemId, bool isStarred, CancellationToken token = default) =>
        ChangeAsync(itemId, item => item.IsStarred = isStarred, token);

    public Task SetArchivedAsync(int itemId, bool isArchived, CancellationToken token = default) =>
        ChangeAsync(itemId, item => item.IsArchived = isArchived, token);

    private async Task<List<Item>> ListAsync(Func<IQueryable<Item>, IQueryable<Item>> filter, CancellationToken token)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);
        var ownItems = context.Items.AsNoTracking().Where(item => item.OwnerId == userId);

        return await filter(ownItems)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .ToListAsync(token);
    }

    // An item that is gone, or is somebody else's, is left alone without an error: the list is simply out of date.
    private async Task ChangeAsync(int itemId, Action<Item> change, CancellationToken token)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);
        var item = await context.Items.SingleOrDefaultAsync(item => item.Id == itemId && item.OwnerId == userId, token);
        if (item is null) return;

        change(item);
        item.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(token);
    }
}