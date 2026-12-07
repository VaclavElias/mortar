using Microsoft.Extensions.Options;

namespace Mortar.Services;

/// <summary>
/// Builds the demo: one user that every visitor of the demo shares, with the content of <see cref="DemoContent"/>.
/// It is an ordinary user with its own rows; what makes it a demo is that it is signed in read only.
/// </summary>
public class DemoService(IDbContextFactory<MortarDbContext> contextFactory, TimeProvider timeProvider, IOptions<DemoOptions> options)
{
    /// <summary>
    /// Returns the demo user, or <c>null</c> when the demo has not been built.
    /// </summary>
    public async Task<User?> GetUserAsync(CancellationToken token = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(token);

        return await context.UserLogins.AsNoTracking()
            .Where(login => login.Provider == DemoContent.Provider && login.ProviderKey == DemoContent.Version)
            .Select(login => login.User)
            .SingleOrDefaultAsync(token);
    }

    /// <summary>
    /// Makes sure the demo is there and current, and says whether it was built. It is built when there is none,
    /// when its content is of another version, and when it is older than <see cref="DemoOptions.RebuildAfterDays"/>;
    /// an older demo is deleted in the same transaction.
    /// </summary>
    public async Task<bool> EnsureAsync(CancellationToken token = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var oldest = now.AddDays(-options.Value.RebuildAfterDays);

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var logins = await context.UserLogins.AsNoTracking()
            .Where(login => login.Provider == DemoContent.Provider)
            .Select(login => new { login.ProviderKey, login.UserId, login.User!.CreatedAt })
            .ToListAsync(token);

        if (logins is [{ ProviderKey: DemoContent.Version } current] && current.CreatedAt > oldest) return false;

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        // Items, views and projects do not go with their owner, so they go first.
        var oldUserIds = logins.ConvertAll(login => login.UserId);
        await context.Items.Where(item => oldUserIds.Contains(item.OwnerId)).ExecuteDeleteAsync(token);
        await context.Views.Where(view => oldUserIds.Contains(view.OwnerId)).ExecuteDeleteAsync(token);
        await context.Projects.Where(project => oldUserIds.Contains(project.OwnerId)).ExecuteDeleteAsync(token);
        await context.Users.Where(user => oldUserIds.Contains(user.Id)).ExecuteDeleteAsync(token);

        var content = DemoContent.Create(now);
        context.Users.Add(content.User);
        context.Views.AddRange(content.Views);
        context.Items.AddRange(content.Items);
        await context.SaveChangesAsync(token);

        await transaction.CommitAsync(token);

        return true;
    }
}