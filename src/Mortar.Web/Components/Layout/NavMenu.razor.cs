namespace Mortar.Web.Components.Layout;

/// <summary>
/// The sidebar: the views, the user's projects and the box that creates one.
/// </summary>
public partial class NavMenu : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private List<Project> _projects = [];
    private bool _isAddingProject;
    private bool _focusProjectName;
    private string _newProjectName = "";
    private ElementReference _projectNameInput;

    [Inject]
    private ProjectService ProjectService { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        ProjectService.Changed += OnProjectsChanged;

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
        ProjectService.Changed -= OnProjectsChanged;

        _disposal.Cancel();
        _disposal.Dispose();
    }

    private async Task AddProjectAsync()
    {
        if (string.IsNullOrWhiteSpace(_newProjectName)) return;

        var project = await ProjectService.CreateAsync(_newProjectName, _disposal.Token);
        CancelAddingProject();

        Navigation.NavigateTo($"projects/{project.Id}");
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

    private async Task LoadProjectsAsync() => _projects = await ProjectService.GetProjectsAsync(_disposal.Token);
}