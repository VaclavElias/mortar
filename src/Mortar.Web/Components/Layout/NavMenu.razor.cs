using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Layout;

/// <summary>
/// The sidebar: the lists, then the user's projects and views, each with a box that creates one
/// and a menu on every row, and the names of the labels between them. The inbox, the starred items, a project
/// and a label name each show how many open items they hold, counted again whenever <see cref="ChangeNotifier"/> says something changed.
/// </summary>
public partial class NavMenu(ProjectService projectService, ViewService viewService, LabelService labelService, ItemService itemService, ChangeNotifier changes, LabelDrag labelDrag, NavigationManager navigation) : CancellableComponent
{
    private List<Project> _projects = [];
    private List<View> _views = [];
    private List<LabelName> _labelNames = [];
    private OpenCounts _openCounts = OpenCounts.None;
    private bool _isAddingProject;
    private bool _isAddingView;

    // The one row that is being renamed or is asking whether to delete; every other row is a link.
    private (RowKind Kind, int Id, RowAction Action)? _openRow;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// Raised by the "New item" button. The shell shows the dialog, outside the drawer the sidebar is on a narrow screen.
    /// </summary>
    [Parameter]
    public EventCallback OnNewItem { get; set; }

    private enum RowKind
    {
        Project,
        View
    }

    private enum RowAction
    {
        Rename,
        Delete
    }

    protected override async Task OnInitializedAsync()
    {
        changes.Changed += OnChanged;

        await LoadAsync();
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing) changes.Changed -= OnChanged;

        base.Dispose(isDisposing);
    }

    // The label's page takes the rest of the address as the name, so a slash in a name stays a slash.
    private static string LabelAddress(string name) => $"labels/{string.Join('/', name.Split('/').Select(Uri.EscapeDataString))}";

    private bool IsOpen(RowKind kind, int id, RowAction action) => _openRow == (kind, id, action);

    private void OpenRow(RowKind kind, int id, RowAction action) => _openRow = (kind, id, action);

    private void CloseRow() => _openRow = null;

    private async Task AddProjectAsync(string name)
    {
        var project = await projectService.CreateAsync(name, DisposalToken);
        _isAddingProject = false;

        navigation.NavigateTo($"projects/{project.Id}");
    }

    private async Task RenameProjectAsync(Project project, string name)
    {
        await projectService.RenameAsync(project.Id, name, DisposalToken);
        CloseRow();
    }

    // A page that shows the deleted project or view leaves by itself when it hears of the change.
    private async Task DeleteProjectAsync(Project project)
    {
        await projectService.DeleteAsync(project.Id, DisposalToken);
        CloseRow();
    }

    private async Task AddViewAsync(string name)
    {
        var view = await viewService.CreateAsync(name, DisposalToken);
        _isAddingView = false;

        navigation.NavigateTo($"cards/{view.Id}");
    }

    private async Task RenameViewAsync(View view, string name)
    {
        await viewService.RenameAsync(view.Id, name, DisposalToken);
        CloseRow();
    }

    private async Task DeleteViewAsync(View view)
    {
        await viewService.DeleteAsync(view.Id, DisposalToken);
        CloseRow();
    }

    // Something of the user's changed, here or on a page: the event comes from that code, so go back through the renderer.
    // An item that was ticked, starred, archived, moved or labelled changes the counts and nothing else of the sidebar.
    private void OnChanged(DataChange change) => _ = InvokeAsync(async () =>
    {
        if (change == DataChange.Items)
        {
            _openCounts = await itemService.GetOpenCountsAsync(DisposalToken);
        }
        else
        {
            await LoadAsync();
        }

        StateHasChanged();
    });

    private async Task LoadAsync()
    {
        _projects = await projectService.GetProjectsAsync(DisposalToken);
        _views = await viewService.GetViewsAsync(DisposalToken);
        _labelNames = await labelService.GetNamesAsync(DisposalToken);
        _openCounts = await itemService.GetOpenCountsAsync(DisposalToken);
    }
}