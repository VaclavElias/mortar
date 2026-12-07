namespace Mortar.Services;

/// <summary>
/// Reads and changes what the signed-in user has chosen for themselves.
/// </summary>
public class UserSettingsService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser)
{
    /// <summary>
    /// Returns the user's settings; the defaults when the user is gone.
    /// </summary>
    public async Task<UserSettings> GetAsync(CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var user = await context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, token);

        return user?.Settings ?? new UserSettings();
    }

    /// <summary>
    /// Sets the colour of the main buttons; <c>null</c> goes back to Mortar's own.
    /// </summary>
    public async Task SetPrimaryColourAsync(Colour? colour, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var user = await context.Users.SingleOrDefaultAsync(user => user.Id == userId, token);
        if (user is null) return;

        user.Settings.PrimaryColour = colour;
        await context.SaveChangesAsync(token);
    }

    /// <summary>
    /// Sets how the cards page shows an item's labels.
    /// </summary>
    public async Task SetCardLabelsAsync(CardLabelDisplay display, CancellationToken token = default)
    {
        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var user = await context.Users.SingleOrDefaultAsync(user => user.Id == userId, token);
        if (user is null) return;

        user.Settings.CardLabels = display;
        await context.SaveChangesAsync(token);
    }
}