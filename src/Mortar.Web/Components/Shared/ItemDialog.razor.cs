using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item in a dialog, to read and to change. Whoever shows it gives the item's id, takes the dialog away
/// when <see cref="OnClosed"/> is raised and reloads what it lists.
/// </summary>
public partial class ItemDialog(ItemService itemService, ProjectService projectService, LabelService labelService) : CancellableComponent, IAsyncDisposable
{
    private ModalDialog? _dialog;
    private ElementReference _saveButton;
    private Item? _item;
    private List<Project> _projects = [];
    private List<Label> _labels = [];
    private string _title = "";
    private string _body = "";
    private bool _isLoaded;
    private bool _isPreview;
    private bool _isStored;
    private int _refusedTicks;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter, EditorRequired]
    public int ItemId { get; set; }

    [Parameter]
    public EventCallback OnClosed { get; set; }

    // An item is changed by its owner and by an editor of a project that holds it; a viewer reads it.
    private bool CanEdit => _item?.Projects.Exists(project => project.CanEdit) ?? false;

    // Who added the item is said where it can be somebody else: on an item a member added, and on every item
    // of a project that is shared with the user. An item of the user's own that the user added says only when.
    private string? AddedBy => _item is { CreatedBy: { } creator } item && (item.CreatedById != item.OwnerId || item.Projects.Exists(project => project.Role != ProjectRole.Owner))
        ? creator.DisplayName
        : null;

    protected override async Task OnInitializedAsync()
    {
        _projects = await projectService.GetProjectsAsync(DisposalToken);
        _labels = await labelService.GetLabelsAsync(DisposalToken);
        _item = await itemService.GetAsync(ItemId, DisposalToken);

        _title = _item?.Title ?? "";
        _body = _item?.Body ?? "";
        _isPreview = _body.Length > 0 || !CanEdit;
        _isLoaded = true;
    }

    // The page can be left with the dialog open, by the browser's Back: what is typed is stored then too.
    // After an ordinary close it is stored already, and this does nothing.
    public async ValueTask DisposeAsync()
    {
        Dispose();

        await SaveTextAsync();
    }

    private Task CloseAsync() => _dialog?.CloseAsync() ?? Task.CompletedTask;

    private async Task OnDialogClosedAsync()
    {
        await SaveTextAsync();
        await OnClosed.InvokeAsync();
    }

    // An emptied title goes back to what it was: an item always has one.
    private async Task SaveTextAsync()
    {
        if (_item is null) return;

        if (string.IsNullOrWhiteSpace(_title)) _title = _item.Title;

        // The text is taken as it is now: typing can go on while it is stored, and what comes then is not stored yet.
        var (title, body) = (_title.Trim(), _body);

        if (title == _item.Title && body == _item.Body) return;

        await itemService.UpdateAsync(_item.Id, title, body);

        _item.Title = title;
        _item.Body = body;

        // Nothing was stored for a read-only user, so nothing says that it was.
        _isStored = !IsReadOnly;
    }

    // "Save" stores the text and shows the notes as they read, and "Edit" brings the box back. With no notes
    // there is nothing to show, so the box stays.
    private async Task TogglePreviewAsync()
    {
        await SaveTextAsync();
        _isPreview = !_isPreview && _body.Length > 0;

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

    private async Task ToggleDoneAsync()
    {
        if (_item is null) return;

        await itemService.SetDoneAsync(_item.Id, !_item.IsDone);
        await ReloadItemAsync();

        // Nothing was stored for a read-only user, and the browser has drawn the tick already: a new key draws the box again.
        if (IsReadOnly) _refusedTicks++;
    }

    private async Task ToggleStarredAsync()
    {
        if (_item is null) return;

        await itemService.SetStarredAsync(_item.Id, !_item.IsStarred);
        await ReloadItemAsync();
    }

    private async Task ToggleArchivedAsync()
    {
        if (_item is null) return;

        await itemService.SetArchivedAsync(_item.Id, !_item.IsArchived);
        await ReloadItemAsync();
    }

    private async Task ToggleProjectAsync(Project project, bool isIn)
    {
        if (_item is null) return;

        await itemService.SetInProjectAsync(_item.Id, project.Id, !isIn);
        await ReloadItemAsync();
    }

    private async Task ToggleLabelAsync(Label label, bool isOn)
    {
        if (_item is null) return;

        await itemService.SetLabelAsync(_item.Id, label.Id, !isOn);
        await ReloadItemAsync();
    }

    // What is typed in the two boxes is kept: only the stored text is read again, to compare against.
    private async Task ReloadItemAsync()
    {
        await SaveTextAsync();

        _item = await itemService.GetAsync(ItemId, DisposalToken);
    }
}