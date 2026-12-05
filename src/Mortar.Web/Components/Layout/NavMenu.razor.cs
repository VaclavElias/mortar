namespace Mortar.Web.Components.Layout;

/// <summary>
/// The sidebar: the views, the user's projects and the box that creates one.
/// </summary>
public partial class NavMenu(ProjectService projectService, NavigationManager navigation) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private List<Project> _projects = [];
    private bool _isAddingProject;
    private bool _focusProjectName;
    private string _newProjectName = "";
    private ElementReference _projectNameInput;

    protected override async Task OnInitializedAsync()
    {
        projectService.Changed += OnProjectsChanged;

        await LoadProjectsAsync();
    }

    // The name box exists only after the render that follows "New project", so it is focused here.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusProjectName) return;

        _focusProjectName = false;
        await _projectNameInput.FocusAsync();
    }

    public void Dispose()
    {
        projectService.Changed -= OnProjectsChanged;

        _disposal.Cancel();
        _disposal.Dispose();
    }

    private async Task AddProjectAsync()
    {
        if (string.IsNullOrWhiteSpace(_newProjectName)) return;

        var project = await projectService.CreateAsync(_newProjectName, _disposal.Token);
        CancelAddingProject();

        navigation.NavigateTo($"projects/{project.Id}");
    }

    private void StartAddingProject()
    {
        _isAddingProject = true;
        _focusProjectName = true;
    }

    private void CancelAddingProject()
    {
        _isAddingProject = false;
        _newProjectName = "";
    }

    // A page renamed or deleted a project: the event comes from that page's code, so go back through the renderer.
    private void OnProjectsChanged() => _ = InvokeAsync(async () =>
    {
        await LoadProjectsAsync();
        StateHasChanged();
    });

    private async Task LoadProjectsAsync() => _projects = await projectService.GetProjectsAsync(_disposal.Token);
}