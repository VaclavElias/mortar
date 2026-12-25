namespace Mortar.Web.Components.Shared;

/// <summary>
/// What a user typed in an item's dialog and could not be stored when the dialog went, kept for the circuit:
/// the dialog hands its draft over as it closes or as its page is left, <see cref="DraftBar"/> says so in the
/// shell, and the item's dialog takes the draft up again when it is next opened. A page that is loaded anew
/// is a new circuit, and the drafts are gone with the old one.
/// </summary>
public sealed class UnsavedDrafts
{
    private readonly List<ItemDraft> _drafts = [];

    /// <summary>
    /// Raised when a draft was kept or taken. It comes from the code that did so, so a component goes back
    /// through its renderer before it draws.
    /// </summary>
    public event Action? Changed;

    public IReadOnlyList<ItemDraft> Drafts => _drafts;

    /// <summary>
    /// Keeps a draft, in place of an older one of the same item.
    /// </summary>
    public void Keep(ItemDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        _drafts.RemoveAll(kept => kept.ItemId == draft.ItemId);
        _drafts.Add(draft);

        Changed?.Invoke();
    }

    /// <summary>
    /// Hands over the draft kept for an item and forgets it, or returns null when there is none.
    /// </summary>
    public ItemDraft? Take(int itemId)
    {
        var draft = _drafts.Find(kept => kept.ItemId == itemId);

        if (draft is null) return null;

        _drafts.Remove(draft);
        Changed?.Invoke();

        return draft;
    }
}