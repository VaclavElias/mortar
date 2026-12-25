namespace Mortar.Services;

/// <summary>
/// Stores an edit of an item's title and notes so that it overwrites nothing its user has not seen. Each text is
/// taken by itself: one that was not edited is left alone, one that is stored already needs no write, and one
/// that somebody else changed since the edit began stays as it is stored and makes the save a conflict.
/// </summary>
internal static class ItemTextWriter
{
    // A write that finds the row changed since it was read, by a tick for one, reads the item again: this often at most.
    private const int MaxWrites = 3;

    /// <summary>
    /// Returns the edit as it would be stored, the title trimmed, or throws when the title is empty or a text too long.
    /// </summary>
    internal static ItemTextEdit Checked(ItemTextEdit edit)
    {
        ArgumentNullException.ThrowIfNull(edit);

        var (title, body) = (edit.Title, edit.Body);

        if (title.IsEdited)
        {
            title = title with { Current = RequiredText.Trim(title.Current, Item.TitleMaxLength, "title") };
        }

        if (body.IsEdited && body.Current.Length > Item.BodyMaxLength)
        {
            throw new ArgumentException($"A body has at most {Item.BodyMaxLength} characters.", nameof(edit));
        }

        return edit with { Title = title, Body = body };
    }

    /// <summary>
    /// Stores what of the edit can be stored, and says what came of it and whether anything was written.
    /// </summary>
    /// <remarks>
    /// The stored texts are compared with the edit's originals here, letter by letter, which the database would
    /// not do: its collation holds "Paint" and "paint " equal. The write then goes through only while the row has
    /// the version that was read and the user may still change the item, so nothing comes between the comparison
    /// and the write unnoticed. After a write that was refused the item is read again, and with it the user's access.
    /// </remarks>
    internal static async Task<(ItemTextResult Result, bool IsWritten)> WriteAsync(MortarDbContext context, int userId, ItemTextEdit edit, DateTime now, CancellationToken token)
    {
        for (var writes = 0; ; writes++)
        {
            var stored = await context.Items
                .EditableBy(userId)
                .Where(item => item.Id == edit.ItemId)
                .Select(item => new { item.Title, item.Body, item.Version })
                .SingleOrDefaultAsync(token);

            // Gone, or not the user's to change, perhaps since a moment ago: nothing of the item is handed back.
            if (stored is null) return (new ItemTextResult(ChangeOutcome.Unavailable), false);

            var (writesTitle, writesBody) = (edit.Title.CanReplace(stored.Title), edit.Body.CanReplace(stored.Body));
            var isConflict = edit.Title.ConflictsWith(stored.Title) || edit.Body.ConflictsWith(stored.Body);

            // Nothing can be written, or the row changed under every write: the edit stands, to be sent again.
            if ((!writesTitle && !writesBody) || writes == MaxWrites)
            {
                return (new ItemTextResult(isConflict ? ChangeOutcome.Conflict : ChangeOutcome.Unchanged, stored.Title, stored.Body), false);
            }

            // The text that is not written is set to what was read, which the version says it still is.
            var title = writesTitle ? edit.Title.Current : stored.Title;
            var body = writesBody ? edit.Body.Current : stored.Body;

            var written = await context.Items
                .EditableBy(userId)
                .Where(item => item.Id == edit.ItemId && item.Version == stored.Version)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Title, title)
                    .SetProperty(item => item.Body, body)
                    .SetProperty(item => item.UpdatedAt, now), token);

            if (written > 0) return (new ItemTextResult(isConflict ? ChangeOutcome.Conflict : ChangeOutcome.Saved, title, body), true);
        }
    }
}