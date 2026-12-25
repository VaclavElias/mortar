namespace Mortar.Web.Components.Shared;

/// <summary>
/// Says in the shell that something the user typed in an item's dialog is not stored, for as long as
/// <see cref="UnsavedDrafts"/> keeps it, and opens the item's dialog, which takes the draft up again.
/// </summary>
public partial class DraftBar(UnsavedDrafts unsavedDrafts, ChangeNotifier changes) : CancellableComponent
{
    private int? _openItemId;
    private int? _discardingItemId;

    protected override void OnInitialized() => unsavedDrafts.Changed += OnChanged;

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            unsavedDrafts.Changed -= OnChanged;
        }

        base.Dispose(isDisposing);
    }

    private void Discard(int itemId)
    {
        _discardingItemId = null;
        unsavedDrafts.Take(itemId);
    }

    // The dialog was opened here and not by the page under it, which shows the item as it was: a list or a card
    // loads again when it hears of it.
    private void CloseItem()
    {
        _openItemId = null;
        changes.NotifyItemsElsewhere();
    }

    // A dialog keeps its draft as it goes, from its own code: go back through the renderer.
    private void OnChanged() => _ = InvokeAsync(StateHasChanged);
}