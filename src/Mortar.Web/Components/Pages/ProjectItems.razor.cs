namespace Mortar.Web.Components.Pages;

/// <summary>
/// One project: its items, and the menu that renames or deletes it.
/// </summary>
public partial class ProjectItems : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private Project? _project;
    private bool _isMissing;
    private bool _isRenaming;
    private bool _isConfirmingDelete;
    private string _newName = "";

    [Inject]
    private ProjectService ProjectService { get; set; } = default!;

    [Inject]
    private ItemService ItemService { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public int ProjectId { get; set; }

    // The page instance is reused when the address changes from one project to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_project?.Id == ProjectId) return;

        _isRenaming = false;
        _isConfirmingDelete = false;

        _project = await ProjectService.GetAsync(ProjectId, _disposal.Token);
        _isMissing = _project is null;
    }

    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }

    private Task<List<Item>> LoadItemsAsync(CancellationToken token) => ItemService.GetProjectItemsAsync(ProjectId, token);

    private void StartRenaming()
    {
        _newName = _project?.Name ?? "";
        _isRenaming = true;
    }

    private async Task RenameAsync()
    {
        if (string.IsNullOrWhiteSpace(_newName)) return;

        await ProjectService.RenameAsync(ProjectId, _newName, _disposal.Token);

        _project = await ProjectService.GetAsync(ProjectId, _disposal.Token);
        _isMissing = _project is null;
        _isRenaming = false;
    }

    private async Task DeleteAsync()
    {
        await ProjectService.DeleteAsync(ProjectId, _disposal.Token);

        Navigation.NavigateTo("");
    }
}