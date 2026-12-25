namespace Mortar.Core;

/// <summary>
/// What a user edited of one item's title and notes, as <c>ItemService.SaveTextAsync</c> takes it.
/// </summary>
public sealed record ItemTextEdit(int ItemId, TextEdit Title, TextEdit Body)
{
    public bool HasEdits => Title.IsEdited || Body.IsEdited;
}