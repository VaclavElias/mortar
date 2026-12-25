namespace Mortar.Tests.Services;

/// <summary>
/// Shorthand for a test that only wants an item to have another title and other notes.
/// </summary>
internal static class ItemEdits
{
    /// <summary>
    /// Saves a new title and new notes over those the item was loaded with, as a dialog opened on it would.
    /// </summary>
    internal static Task<ItemTextResult> RewriteAsync(this ItemService itemService, ItemSummary item, string title, string body, CancellationToken token) =>
        itemService.SaveTextAsync(new ItemTextEdit(item.Id, new TextEdit(item.Title, title), new TextEdit(item.Body, body)), token);
}