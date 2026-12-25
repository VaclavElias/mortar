namespace Mortar.Services;

/// <summary>
/// Stores where the signed-in user puts the cards of the cards page. An arrangement is the user's own, of a view
/// or of all the cards, for one number of columns (<see cref="ArrangementKey"/>): a member arranges a shared
/// project among their own cards, and it stays where it is for everybody else.
/// </summary>
/// <remarks>
/// A move is applied to the arrangement as it is stored at that moment, never written from a page's copy: the
/// page names the card and where it goes, and the cards are set out here as <see cref="BoardQueries"/> sets them
/// out. Nothing is stored until a card is moved, and then the whole arrangement, as it is shown.
/// </remarks>
public class CardArrangementService(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser, ChangeNotifier changes, TimeProvider timeProvider)
{
    // A move that finds its arrangement changed since it was read, by another window, is applied again to what
    // is stored by then: this often at most.
    private const int MaxWrites = 3;

    /// <summary>
    /// Puts a card in the place another card has: in another column that card and those below it move down,
    /// and in its own column the cards between the two each move one place towards where it came from.
    /// A card that is not shown, as the place of one, changes nothing.
    /// </summary>
    public Task MoveOntoAsync(ArrangementKey arrangement, int projectId, int targetProjectId, CancellationToken token = default) =>
        ChangeAsync(arrangement, columns => CardMoves.Onto(columns, projectId, targetProjectId), token);

    /// <summary>
    /// Puts a card at the end of a column, counted from 0 at the left, which may be empty. A column that is not
    /// there changes nothing.
    /// </summary>
    public Task MoveToEndAsync(ArrangementKey arrangement, int projectId, int column, CancellationToken token = default) =>
        ChangeAsync(arrangement, columns => CardMoves.ToEndOf(columns, projectId, column), token);

    /// <summary>
    /// Moves a card one place up or down its column, or into the column beside it at the height it has. A card
    /// at the edge it is moved towards stays.
    /// </summary>
    public Task MoveAsync(ArrangementKey arrangement, int projectId, CardDirection direction, CancellationToken token = default) =>
        ChangeAsync(arrangement, columns => CardMoves.Towards(columns, projectId, direction), token);

    /// <summary>
    /// Forgets an arrangement: its cards are then set out from the arrangement changed last, as for a number
    /// of columns the user arranged nothing for. The default order is never forgotten this way.
    /// </summary>
    public async Task ResetAsync(ArrangementKey arrangement, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(arrangement);

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var deleted = await context.CardArrangements
            .Where(stored => stored.UserId == userId && stored.ViewId == arrangement.ViewId && stored.ColumnCount == arrangement.ColumnCount)
            .ExecuteDeleteAsync(token);

        if (deleted > 0) changes.Notify(DataChange.CardsArranged);
    }

    private async Task ChangeAsync(ArrangementKey key, Func<List<List<int>>, bool> move, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentOutOfRangeException.ThrowIfLessThan(key.ColumnCount, 1, nameof(key));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(key.ColumnCount, CardArrangement.MaxColumnCount, nameof(key));

        if (await currentUser.GetIdForWritingAsync() is not { } userId) return;

        for (var writes = 0; writes < MaxWrites; writes++)
        {
            await using var context = await contextFactory.CreateDbContextAsync(token);

            // A view that is gone or somebody else's has no arrangement to change.
            if (key.ViewId is { } viewId && !await context.Views.AnyAsync(view => view.Id == viewId && view.OwnerId == userId, token)) return;

            // The rows are tracked, so the one that is written is the one the cards were set out from.
            var stored = await context.CardArrangements.OfView(userId, key.ViewId).ToListAsync(token);
            var projects = await ShownCards.ReadProjectsAsync(context, userId, key.ViewId, token);
            var columns = new CardPlaces(key.ViewId, projects.ConvertAll(project => project.Id), stored).For(key.ColumnCount);

            if (!move(columns)) return;

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var text = ArrangedColumns.Write(columns);

            if (stored.Find(row => row.ViewId == key.ViewId && row.ColumnCount == key.ColumnCount) is { } arrangement)
            {
                arrangement.Columns = text;
                arrangement.ChangedAt = now;
            }
            else
            {
                context.CardArrangements.Add(new CardArrangement { UserId = userId, ViewId = key.ViewId, ColumnCount = key.ColumnCount, Columns = text, ChangedAt = now });
            }

            try
            {
                await context.SaveChangesAsync(token);
            }
            catch (DbUpdateException)
            {
                // Another window stored a move of its own, made the row first or reset it at the same moment,
                // or the view was deleted: the cards are read again and the move is applied to what is there now.
                continue;
            }

            changes.Notify(DataChange.CardsArranged);

            return;
        }
    }
}