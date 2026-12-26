using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item in a dialog, to read and to change. Whoever shows it gives the item's id, takes the dialog away
/// when <see cref="OnClosed"/> is raised and reloads what it lists. The title and the notes are an
/// <see cref="ItemDraft"/>: only what the user edited is stored, a text that was changed elsewhere meanwhile is
/// shown and not overwritten, and what could not be stored when the dialog goes is kept by <see cref="UnsavedDrafts"/>.
/// </summary>
public partial class ItemDialog(ItemQueries itemQueries, ItemService itemService, ItemPlacementService placementService, ProjectService projectService, LabelService labelService, UnsavedDrafts unsavedDrafts) : CancellableComponent, IAsyncDisposable
{
    private ModalDialog? _dialog;
    private ElementReference _saveButton;
    private ItemDetails? _item;
    private ItemDraft? _draft;
    private List<ProjectSummary> _projects = [];
    private List<Label> _labels = [];
    private Task _turn = Task.CompletedTask;
    private ChangeOutcome? _outcome;
    private bool _isLoaded;
    private bool _isPreview;
    private bool _isAskingDelete;
    private bool _hasLeft;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter, EditorRequired]
    public int ItemId { get; set; }

    [Parameter]
    public EventCallback OnClosed { get; set; }

    // An item is changed by its owner and by an editor of a project that holds it; a viewer reads it.
    private bool CanEdit => _item?.CanChange ?? false;

    // What the line above the notes says of them, beside the button. "Saved" is said only after a save that stored something.
    private string NotesStatus => _draft switch
    {
        { Body.Conflicting: not null } => "Not saved: changed elsewhere",
        { Body.IsEdited: true } => "Not saved yet",
        _ => _outcome == ChangeOutcome.Saved ? "Saved" : ""
    };

    protected override async Task OnInitializedAsync()
    {
        _projects = await projectService.GetProjectsAsync(DisposalToken);
        _labels = await labelService.GetLabelsAsync(DisposalToken);
        _item = await itemQueries.GetAsync(ItemId, DisposalToken);
        _isLoaded = true;

        if (_item is not { } item) return;

        // What could not be stored when the item's dialog last went is taken up again, and shown what is stored now.
        _draft = (CanEdit ? unsavedDrafts.Take(item.Id) : null) ?? new ItemDraft(item.Id, item.Title, item.Body);
        _draft.See(item.Title, item.Body);

        _isPreview = !CanEdit || (item.Body.Length > 0 && !_draft.Body.IsEdited);
    }

    // The page can be left with the dialog open, by the browser's Back: what is typed is stored then too.
    // After an ordinary close it is stored already, and this does nothing.
    public async ValueTask DisposeAsync()
    {
        Dispose();

        await LeaveAsync();
    }

    private Task CloseAsync() => _dialog?.CloseAsync() ?? Task.CompletedTask;

    private async Task OnDialogClosedAsync()
    {
        await LeaveAsync();
        await OnClosed.InvokeAsync();
    }

    // Stores what is typed as the dialog goes, once, whether it was closed or left with its page. Escape closes the
    // dialog before the answer is here, so what could not be stored has no dialog to say so: it is kept for the
    // circuit, and the shell offers it again (DraftBar). What a read-only user typed is nobody's to keep.
    private async Task LeaveAsync()
    {
        if (_hasLeft) return;

        _hasLeft = true;
        await SaveTextAsync();

        if (!IsReadOnly && _draft is { HasEdits: true } draft) unsavedDrafts.Keep(draft);
    }

    private Task SaveTextAsync() => InTurnAsync(StoreTextAsync);

    private Task ReloadItemAsync() => InTurnAsync(LoadItemAsync);

    // One at a time: a save or a reload waits for the one before it, however that ended, so an older answer
    // never comes in over a newer one. What is typed meanwhile is in the next save.
    private Task InTurnAsync(Func<Task> work)
    {
        _turn = RunAfterAsync(_turn, work);

        return _turn;
    }

    private static async Task RunAfterAsync(Task earlier, Func<Task> work)
    {
        // Completes when the earlier one has, without its error: whoever asked for that one hears of it.
        await Task.WhenAny(earlier);
        await work();
    }

    private async Task StoreTextAsync()
    {
        if (_draft is not { } draft) return;

        var edit = draft.ToEdit();

        if (!edit.HasEdits) return;

        var result = await itemService.SaveTextAsync(edit);

        draft.Apply(edit, result);
        _outcome = result.Outcome;
    }

    // What is typed is stored first, then the item is read again: a text the user has not touched follows what
    // is stored, and one the user is editing stays. An item that is gone while something typed is not stored
    // stays on the screen, so the text can be copied.
    private async Task LoadItemAsync()
    {
        await StoreTextAsync();

        var item = await itemQueries.GetAsync(ItemId, DisposalToken);

        if (item is null && _draft is { HasEdits: true })
        {
            _outcome = ChangeOutcome.Unavailable;

            return;
        }

        _item = item;

        if (item is not null) _draft?.See(item.Title, item.Body);
    }

    // "Save" stores the text and shows the notes as they read, as "Preview" does when all of it is stored
    // already, and "Edit" brings the box back. With no notes there is nothing to show, so the box stays, as it
    // does while the notes are not stored: after a conflict, or without access.
    private async Task TogglePreviewAsync()
    {
        await SaveTextAsync();
        _isPreview = !_isPreview && _draft is { Body: { IsEdited: false, Current.Length: > 0 } };

        if (!_isPreview || DisposalToken.IsCancellationRequested) return;

        // Ctrl+Enter presses "Save" from the box, which now goes: the focus moves to the button, so that Enter
        // brings the box back. After a click the button has it already.
        try
        {
            await _saveButton.FocusAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and with it the button to focus.
        }
    }

    private async Task ToggleStarredAsync()
    {
        if (_item is null) return;

        await itemService.SetStarredAsync(_item.Id, !_item.IsStarred);
        await ReloadItemAsync();
    }

    // Archives the item, or takes it out of the archive, and closes the dialog, which stores what is typed as it
    // goes. An item that another window put there already is closed the same. A change that was refused, as the
    // demo's is, leaves the dialog open, and an item that is gone says so.
    private async Task ArchiveAndCloseAsync()
    {
        if (_item is not { } item) return;

        var outcome = await itemService.SetArchivedAsync(item.Id, !item.IsArchived);

        if (outcome == ChangeOutcome.Unavailable)
        {
            await ReloadItemAsync();
        }
        else if (outcome != ChangeOutcome.ReadOnly && !DisposalToken.IsCancellationRequested)
        {
            await CloseAsync();
        }
    }

    // Deletes the item for good, in its turn, and closes the dialog: what is typed goes with the item, so nothing
    // of it is stored or kept as the dialog goes. A deletion that was refused, as the demo's is, leaves the
    // dialog as it was, and one that found the item gone already says so.
    private async Task DeleteAsync()
    {
        if (_item is not { } item) return;

        var outcome = ChangeOutcome.Unchanged;
        await InTurnAsync(async () => outcome = await itemService.DeleteAsync(item.Id));
        _isAskingDelete = false;

        if (outcome == ChangeOutcome.Unavailable)
        {
            await ReloadItemAsync();
        }
        else if (outcome == ChangeOutcome.Saved && !DisposalToken.IsCancellationRequested)
        {
            _hasLeft = true;
            await CloseAsync();
        }
    }

    private async Task ToggleProjectAsync(ProjectSummary project, bool isIn)
    {
        if (_item is null) return;

        await placementService.SetInProjectAsync(_item.Id, project.Id, !isIn);
        await ReloadItemAsync();
    }

    private async Task ToggleLabelAsync(Label label, bool isOn)
    {
        if (_item is null) return;

        await placementService.SetLabelAsync(_item.Id, label.Id, !isOn);
        await ReloadItemAsync();
    }
}