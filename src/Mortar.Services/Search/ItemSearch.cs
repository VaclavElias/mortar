namespace Mortar.Services;

/// <summary>
/// Finds the items a search asks for. <see cref="SearchQuery"/> reads the text and knows nothing of the database;
/// this is the half that does.
/// </summary>
internal static class ItemSearch
{
    /// <summary>
    /// Leaves the items the search asks for. It says nothing of access to an item itself: start from the items
    /// the user may see.
    /// </summary>
    internal static IQueryable<Item> ApplyTo(this SearchQuery query, IQueryable<Item> items, int userId)
    {
        foreach (var pattern in query.Patterns)
        {
            items = items.Where(item => EF.Functions.Like(item.Title, pattern, SearchPattern.Escape) || EF.Functions.Like(item.Body, pattern, SearchPattern.Escape));
        }

        foreach (var label in query.Labels)
        {
            items = items.WithLabelWritten(label, userId);
        }

        foreach (var project in query.Projects)
        {
            items = items.InProjectWritten(project, userId);
        }

        if (query.IsStarred) items = items.StarredBy(userId);
        if (query.IsInInbox) items = items.InInboxOf(userId);

        var isInArchive = query.IsInArchive;

        return isInArchive || query.IsOfPage ? items.Where(item => item.IsArchived == isInArchive) : items;
    }
}