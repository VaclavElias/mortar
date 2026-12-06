using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// One item in a dialog, to read and to change. Whoever shows it gives the item's id, takes the dialog away
/// when <see cref="OnClosed"/> is raised and reloads what it lists.
/// </summary>
public partial class ItemDialog(ItemService itemService, ProjectService projectService, LabelService labelService, IJSRuntime js) : ComponentBase, IAsyncDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private ElementReference _dialog;
    private IJSObjectReference? _module;
    private Item? _item;
    private List<Project> _projects = [];
    private List<Label> _labels = [];
    private string _title = "";
    private string _body = "";
    private bool _isLoaded;
    private bool _isPreview;

    [Parameter, EditorRequired]
    public int ItemId { get; set; }

    [Parameter]
    public EventCallback OnClosed { get; set; }

    // The labels of the projects the item is in: only those can go on it.
    private IEnumerable<Label> AvailableLabels => _item is null ? [] : _labels.Where(label => _item.Projects.Any(project => project.Id == label.ProjectId));

    protected override async Task OnInitializedAsync()
    {
        _projects = await projectService.GetProjectsAsync(_disposal.Token);
        _labels = await labelService.GetLabelsAsync(_disposal.Token);
        _item = await itemService.GetAsync(ItemId, _disposal.Token);

        _title = _item?.Title ?? "";
        _body = _item?.Body ?? "";
        _isPreview = _body.Length > 0;
        _isLoaded = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            _module = await js.InvokeAsync<IJSObjectReference>("import", _disposal.Token, "./Components/Shared/ItemDialog.razor.js");
            await _module.InvokeVoidAsync("show", _disposal.Token, _dialog);
        }
        catch (Exception exception) when (exception is JSDisconnectedException or OperationCanceledException)
        {
            // The browser is gone, or the dialog was taken away before it opened: there is nothing to open.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposal.Cancel();
        _disposal.Dispose();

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
            await _module.InvokeVoidAsync("close", _disposal.Token, _dialog);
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

        await itemService.UpdateAsync(_item.Id, _title, _body, _disposal.Token);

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

        await itemService.SetDoneAsync(_item.Id, !_item.IsDone, _disposal.Token);
        await ReloadItemAsync();
    }

    private async Task ToggleStarredAsync()
    {
        if (_item is null) return;

        await itemService.SetStarredAsync(_item.Id, !_item.IsStarred, _disposal.Token);
        await ReloadItemAsync();
    }

    private async Task ToggleArchivedAsync()
    {
        if (_item is null) return;

        await itemService.SetArchivedAsync(_item.Id, !_item.IsArchived, _disposal.Token);
        await ReloadItemAsync();
    }

    private async Task ToggleProjectAsync(Project project, bool isIn)
    {
        if (_item is null) return;

        if (isIn)
        {
            await itemService.RemoveFromProjectAsync(_item.Id, project.Id, _disposal.Token);
        }
        else
        {
            await itemService.AddToProjectAsync(_item.Id, project.Id, _disposal.Token);
        }

        await ReloadItemAsync();
    }

    private async Task ToggleLabelAsync(Label label, bool isOn)
    {
        if (_item is null) return;

        await itemService.SetLabelAsync(_item.Id, label.Id, !isOn, _disposal.Token);
        await ReloadItemAsync();
    }

    // What is typed in the two boxes is kept: only the stored text is read again, to compare against.
    private async Task ReloadItemAsync()
    {
        await SaveTextAsync();

        _item = await itemService.GetAsync(ItemId, _disposal.Token);
    }
}