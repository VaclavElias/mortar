using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// A dialog that captures an item into the inbox or a project, from whatever page is shown. Whoever shows it
/// takes it away when <see cref="OnClosed"/> is raised; the new item reaches the pages through <see cref="ItemService.Captured"/>.
/// </summary>
public partial class NewItemDialog(ItemService itemService, ProjectService projectService, NavigationManager navigation, IJSRuntime js) : CancellableComponent, IAsyncDisposable
{
    private const string ProjectPagePrefix = "projects/";

    private ElementReference _dialog;
    private IJSObjectReference? _module;
    private List<Project> _projects = [];
    private int? _projectId;
    private string _title = "";
    private bool _isAdding;

    [Parameter]
    public EventCallback OnClosed { get; set; }

    // The project whose page is shown is where a new item most likely goes; on any other page that is the inbox.
    // A project shared with the user only to look at is no place for one.
    protected override async Task OnInitializedAsync()
    {
        _projects = (await projectService.GetProjectsAsync(DisposalToken)).FindAll(project => project.CanEdit);

        var page = navigation.ToBaseRelativePath(navigation.Uri);

        if (page.StartsWith(ProjectPagePrefix, StringComparison.OrdinalIgnoreCase)
            && int.TryParse(page.AsSpan(ProjectPagePrefix.Length), out var projectId)
            && _projects.Any(project => project.Id == projectId))
        {
            _projectId = projectId;
        }
    }

    // The script is ItemDialog's: it opens any dialog as the browser's modal one.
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

    // A second Enter while the first is being stored adds nothing.
    private async Task AddAsync()
    {
        if (_isAdding || string.IsNullOrWhiteSpace(_title)) return;

        _isAdding = true;

        if (_projectId is { } projectId)
        {
            await itemService.CaptureAsync(_title, projectId, DisposalToken);
        }
        else
        {
            await itemService.CaptureAsync(_title, DisposalToken);
        }

        await CloseAsync();
    }

    // Asks the browser to close the dialog; its close event then raises OnClosed, as it does after Escape.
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
}