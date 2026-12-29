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
        var userId = currentUser.GetId();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var user = await context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, token);

        return user?.Settings ?? new UserSettings();
    }

    /// <summary>
    /// Sets the colour of the main buttons; <c>null</c> goes back to Mortar's own.
    /// </summary>
    public Task SetPrimaryColourAsync(Colour? colour, CancellationToken token = default) => ChangeAsync(settings => settings.PrimaryColour = colour, token);

    /// <summary>
    /// Sets how the cards page shows an item's labels.
    /// </summary>
    public Task SetCardLabelsAsync(CardLabelDisplay display, CancellationToken token = default) => ChangeAsync(settings => settings.CardLabels = display, token);

    /// <summary>
    /// Sets how many cards the cards page puts side by side with every project, and in every view that has
    /// no layout of its own.
    /// </summary>
    public Task SetCardLayoutAsync(CardLayout layout, CancellationToken token = default) => ChangeAsync(settings => settings.CardLayout = layout, token);

    /// <summary>
    /// Sets how many cards the cards page puts side by side in one view of the user's, which then keeps that
    /// whatever the other views show. A view that is missing or somebody else's gets none. The layouts of
    /// views that are gone are dropped on the way.
    /// </summary>
    public async Task SetViewCardLayoutAsync(int viewId, CardLayout layout, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var viewIds = await context.Views.Where(view => view.OwnerId == userId).Select(view => view.Id).ToListAsync(token);

        if (!viewIds.Contains(viewId)) return;

        var user = await context.Users.SingleOrDefaultAsync(user => user.Id == userId, token);

        if (user is null) return;

        // The list is replaced, not changed: the settings are one JSON value, written when a property of it is another.
        user.Settings.ViewCardLayouts =
        [
            .. (user.Settings.ViewCardLayouts ?? []).Where(own => own.ViewId != viewId && viewIds.Contains(own.ViewId)),
            new ViewCardLayout { ViewId = viewId, Layout = layout }
        ];
        await context.SaveChangesAsync(token);
    }

    /// <summary>
    /// Sets how much room the rows of every list and card take.
    /// </summary>
    public Task SetDensityAsync(Density density, CancellationToken token = default) => ChangeAsync(settings => settings.Density = density, token);

    /// <summary>
    /// Remembers the season and whether the artwork should stay still.
    /// </summary>
    public Task SetSeasonAsync(Season season, bool reduceMotion, CancellationToken token = default) => ChangeAsync(settings =>
    {
        settings.Season = season;
        settings.ReduceMotion = reduceMotion;
    }, token);

    /// <summary>
    /// Remembers the view the cards page shows, so it opens there next time; <c>null</c> is every project.
    /// A view that is missing or somebody else's is not remembered.
    /// </summary>
    public async Task SetCardsViewAsync(int? viewId, CancellationToken token = default)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        if (viewId is not null && !await context.Views.AnyAsync(view => view.Id == viewId && view.OwnerId == userId, token)) return;

        var user = await context.Users.SingleOrDefaultAsync(user => user.Id == userId, token);

        if (user is null) return;

        user.Settings.CardsViewId = viewId;
        await context.SaveChangesAsync(token);
    }

    private async Task ChangeAsync(Action<UserSettings> change, CancellationToken token)
    {
        if (currentUser.GetIdForWriting() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var user = await context.Users.SingleOrDefaultAsync(user => user.Id == userId, token);

        if (user is null) return;

        change(user.Settings);
        await context.SaveChangesAsync(token);
    }
}