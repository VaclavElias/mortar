using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item in a dialog, to read and to change. Whoever shows it gives the item's id, takes the dialog away
/// when <see cref="OnClosed"/> is raised and reloads what it lists.
/// </summary>
public partial class ItemDialog(ItemService itemService, ProjectService projectService, LabelService labelService, IJSRuntime js) : CancellableComponent, IAsyncDisposable
{
    private ElementReference _dialog;
    private IJSObjectReference? _module;
    private Item? _item;
    private List<Project> _projects = [];
    private List<Label> _labels = [];
    private string _title = "";
    private string _body = "";
    private bool _isLoaded;
    private bool _isPreview;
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

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            _module = await js.InvokeAsync<IJSObjectReference>("import", DisposalToken, "./Components/Shared/ItemDialog.razor.js");
            await _module.InvokeVoidAsync("show", DisposalToken, _dialog);
        }
        catch (Exception exception) when (exception is JSDisconnectedException or OperationCanceledException)
        {
            // The browser is gone, or the dialog was taken away before it opened: there is nothing to open.
        }
    }

    public async ValueTask DisposeAsync()
    {
        Dispose();

        if (_module is null) return;

        try
        {
            await _module.InvokeVoidAsync("release");
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and the page's state with it.
        }
    }

    // Asks the browser to close the dialog; its close event then comes back as OnDialogClosedAsync, as it does after Escape.
    private async Task CloseAsync()
    {
        if (_module is null) return;

        try
        {
            await _module.InvokeVoidAsync("close", DisposalToken, _dialog);
        }
        catch (Exception exception) when (exception is JSDisconnectedException or OperationCanceledException)
        {
            // The browser is gone, and the dialog with it.
        }
    }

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

        if (_title.Trim() == _item.Title && _body == _item.Body) return;

        await itemService.UpdateAsync(_item.Id, _title, _body, DisposalToken);

        _item.Title = _title.Trim();
        _item.Body = _body;
    }

    private async Task TogglePreviewAsync()
    {
        await SaveTextAsync();
        _isPreview = !_isPreview;
    }

    private async Task ToggleDoneAsync()
    {
        if (_item is null) return;

        await itemService.SetDoneAsync(_item.Id, !_item.IsDone, DisposalToken);
        await ReloadItemAsync();

        // Nothing was stored for a read-only user, and the browser has drawn the tick already: a new key draws the box again.
        if (IsReadOnly) _refusedTicks++;
    }

    private async Task ToggleStarredAsync()
    {
        if (_item is null) return;

        await itemService.SetStarredAsync(_item.Id, !_item.IsStarred, DisposalToken);
        await ReloadItemAsync();
    }

    private async Task ToggleArchivedAsync()
    {
        if (_item is null) return;

        await itemService.SetArchivedAsync(_item.Id, !_item.IsArchived, DisposalToken);
        await ReloadItemAsync();
    }

    private async Task ToggleProjectAsync(Project project, bool isIn)
    {
        if (_item is null) return;

        if (isIn)
        {
            await itemService.RemoveFromProjectAsync(_item.Id, project.Id, DisposalToken);
        }
        else
        {
            await itemService.AddToProjectAsync(_item.Id, project.Id, DisposalToken);
        }

        await ReloadItemAsync();
    }

    private async Task ToggleLabelAsync(Label label, bool isOn)
    {
        if (_item is null) return;

        await itemService.SetLabelAsync(_item.Id, label.Id, !isOn, DisposalToken);
        await ReloadItemAsync();
    }

    // What is typed in the two boxes is kept: only the stored text is read again, to compare against.
    private async Task ReloadItemAsync()
    {
        await SaveTextAsync();

        _item = await itemService.GetAsync(ItemId, DisposalToken);
    }
}