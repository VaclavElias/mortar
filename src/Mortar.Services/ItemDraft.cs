namespace Mortar.Services;

/// <summary>
/// What a user is doing to an item's title and notes in its dialog. A save sends only what was edited
/// (<see cref="ToEdit"/>) and the draft takes in what came of it (<see cref="Apply"/>); a reload of the item
/// is shown to it with <see cref="See"/>. It reads and stores nothing itself.
/// </summary>
public sealed class ItemDraft(int itemId, string title, string body)
{
    public int ItemId { get; } = itemId;

    public DraftText Title { get; } = new(title, isRequired: true);

    public DraftText Body { get; } = new(body);

    /// <summary>
    /// Whether anything the user typed is not stored yet.
    /// </summary>
    public bool HasEdits => Title.IsEdited || Body.IsEdited;

    /// <summary>
    /// The draft as it is now, for a save. Typing can go on meanwhile: what comes then is in the next one.
    /// </summary>
    public ItemTextEdit ToEdit()
    {
        // An emptied title goes back to what it was: an item always has one.
        if (string.IsNullOrWhiteSpace(Title.Current)) Title.Current = Title.Original;

        return new ItemTextEdit(ItemId, Title.ToEdit(), Body.ToEdit());
    }

    /// <summary>
    /// Takes in the item's texts as a reload found them (<see cref="DraftText.See"/>).
    /// </summary>
    public void See(string title, string body)
    {
        Title.See(title);
        Body.See(body);
    }

    /// <summary>
    /// Takes in what came of saving <paramref name="edit"/>. A save that read nothing, for a user without
    /// access, changes nothing here: what was typed stays as it is.
    /// </summary>
    public void Apply(ItemTextEdit edit, ItemTextResult result)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(result);

        if (result is not { Title: { } title, Body: { } body }) return;

        Title.SeeAfterSave(title, edit.Title.Current);
        Body.SeeAfterSave(body, edit.Body.Current);
    }
}