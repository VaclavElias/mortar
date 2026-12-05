namespace Mortar.Web.Components.Pages;

/// <summary>
/// One project: its items and its menu. The sidebar has the same menu, so the page follows what changes there.
/// </summary>
public partial class ProjectItems(ProjectService projectService, ItemService itemService, ViewService viewService, NavigationManager navigation) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private Project? _project;
    private List<View> _views = [];
    private bool _isMissing;
    private bool _isRenaming;
    private bool _isConfirmingDelete;
    private string _newName = "";

    [Parameter]
    public int ProjectId { get; set; }

    protected override void OnInitialized()
    {
        projectService.Changed += OnChanged;
        viewService.Changed += OnChanged;
    }

    // The page instance is reused when the address changes from one project to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_project?.Id == ProjectId) return;

        _isRenaming = false;
        _isConfirmingDelete = false;

        _project = await projectService.GetAsync(ProjectId, _disposal.Token);
        _isMissing = _project is null;
        _views = await viewService.GetViewsAsync(_disposal.Token);
    }

    public void Dispose()
    {
        projectService.Changed -= OnChanged;
        viewService.Changed -= OnChanged;

        _disposal.Cancel();
        _disposal.Dispose();
    }

    private Task<List<Item>> LoadItemsAsync(CancellationToken token) => itemService.GetProjectItemsAsync(ProjectId, token);

    private void StartRenaming()
    {
        _newName = _project?.Name ?? "";
        _isRenaming = true;
    }

    private async Task RenameAsync()
    {
        if (string.IsNullOrWhiteSpace(_newName)) return;

        await projectService.RenameAsync(ProjectId, _newName, _disposal.Token);

        _project = await projectService.GetAsync(ProjectId, _disposal.Token);
        _isMissing = _project is null;
        _isRenaming = false;
    }

    // The project is gone after this, and OnChanged leaves the page.
    private Task DeleteAsync() => projectService.DeleteAsync(ProjectId, _disposal.Token);

    // The project or a view changed, here or in the sidebar: the event comes from that code, so go back through
    // the renderer. A project that was here and is gone was deleted, and the page leaves for the inbox.
    private void OnChanged() => _ = InvokeAsync(async () =>
    {
        var project = await projectService.GetAsync(ProjectId, _disposal.Token);

        if (project is null && _project is not null)
        {
            navigation.NavigateTo("");
            return;
        }

        _project = project;
        _isMissing = project is null;
        _views = await viewService.GetViewsAsync(_disposal.Token);

        StateHasChanged();
    });
}