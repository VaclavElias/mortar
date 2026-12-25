namespace Mortar.Services;

/// <summary>
/// What a user edited of one item's title and notes, as <see cref="ItemService.SaveTextAsync"/> takes it.
/// </summary>
public sealed record ItemTextEdit(int ItemId, TextEdit Title, TextEdit Body)
{
    public bool HasEdits => Title.IsEdited || Body.IsEdited;
}