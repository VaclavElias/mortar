namespace Mortar.Services;

/// <summary>
/// Reads the cards page for the signed-in user: the projects as cards, where the user put them, the ids of the
/// items on each and every item once (<see cref="Board"/>). It reads and changes nothing.
/// </summary>
public class BoardQueries(IDbContextFactory<MortarDbContext> contextFactory, CurrentUser currentUser)
{
    /// <summary>
    /// Returns the board: the inbox and the other projects, the user's own and those shared with the user, with
    /// the user's arrangements of them. With a view, only the inbox and that view's projects, and the view's
    /// arrangements; without one, every project. A card holds its items that are not archived, the open ones
    /// first and the done ones below, each group newest first, and on each the labels of the card's own project.
    /// </summary>
    public async Task<Board> GetAsync(int? viewId = null, CancellationToken token = default)
    {
        var userId = await currentUser.GetIdAsync();

        await using var context = await contextFactory.CreateDbContextAsync(token);

        var projects = await ShownCards.ReadProjectsAsync(context, userId, viewId, token);
        var arrangements = await context.CardArrangements.AsNoTracking().OfView(userId, viewId).ToListAsync(token);

        Access.SetRoles(projects, userId);

        var projectIds = projects.ConvertAll(project => project.Id);
        var shown = context.Items.AsNoTracking()
            .VisibleTo(userId)
            .Where(item => !item.IsArchived && item.Projects.Any(project => projectIds.Contains(project.Id)));

        var items = await shown
            .OrderBy(item => item.IsDone)
            .ThenByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Select(item => new { item.Id, item.Title, item.Body, item.IsDone })
            .ToListAsync(token);

        // Whether the user may change an item does not depend on the cards shown: the project that gives the right may be on none of them.
        var changeable = (await shown.EditableBy(userId).Select(item => item.Id).ToListAsync(token)).ToHashSet();

        var placements = await context.Projects.AsNoTracking()
            .Where(project => projectIds.Contains(project.Id))
            .SelectMany(project => project.Items.Where(item => !item.IsArchived), (project, item) => new { ProjectId = project.Id, ItemId = item.Id })
            .ToListAsync(token);

        var labels = await context.Labels.AsNoTracking()
            .Where(label => projectIds.Contains(label.ProjectId))
            .SelectMany(label => label.Items.Where(item => !item.IsArchived), (label, item) => new { label.ProjectId, ItemId = item.Id, Label = new BoardLabel(label.Id, label.Name, label.Colour) })
            .ToListAsync(token);

        // The items come in the order of a card, so their place in the list is their place on every card.
        var places = items.Select((item, place) => (item.Id, place)).ToDictionary(pair => pair.Id, pair => pair.place);
        var itemIds = placements.Where(placement => places.ContainsKey(placement.ItemId)).ToLookup(placement => placement.ProjectId, placement => placement.ItemId);
        var labelsOn = labels.ToLookup(label => label.ProjectId);

        var cards = projects
            .Select(project => new BoardCard
            {
                ProjectId = project.Id,
                Name = project.Name,
                IsInbox = project.IsInbox,
                Colour = project.Colour,
                Role = project.Role,
                ItemIds = [.. itemIds[project.Id].OrderBy(itemId => places[itemId])],
                Labels = labelsOn[project.Id]
                    .GroupBy(label => label.ItemId, label => label.Label)
                    .ToDictionary(group => group.Key, IReadOnlyList<BoardLabel> (group) => [.. group.OrderBy(label => label.Name, StringComparer.OrdinalIgnoreCase)])
            })
            .ToList();

        // The cards go where the user put them, which the board works out for the number of columns it is asked for.
        var cardPlaces = new CardPlaces(viewId, projectIds, arrangements);

        return new Board(cards, items.Select(item => new BoardItem(item.Id, item.Title, item.Body, item.IsDone, changeable.Contains(item.Id))), cardPlaces);
    }
}