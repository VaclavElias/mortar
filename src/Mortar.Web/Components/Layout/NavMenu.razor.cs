using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Layout;

/// <summary>
/// The sidebar: the lists, then the user's projects and views, each with a box that creates one
/// and a menu on every row, and the names of the labels between them. The inbox, the starred items, a project
/// and a label name each show how many open items they hold, counted again whenever <see cref="ChangeNotifier"/> says something changed.
/// Of two loads that overlap, the later one's answer is the one taken in (<see cref="LatestRequest"/>).
/// </summary>
public partial class NavMenu(ProjectService projectService, ViewService viewService, LabelService labelService, ItemQueries itemQueries, ChangeNotifier changes, LabelDrag labelDrag, NavigationManager navigation) : CancellableComponent
{
    private readonly LatestRequest _loads = new();

    // Whether the projects, the views and the label names are to be read again, and not the counts alone.
    private bool _areRowsStale = true;

    private List<ProjectSummary> _projects = [];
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

        await RefreshAsync();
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
        var project = await projectService.CreateAsync(name);
        _isAddingProject = false;

        navigation.NavigateTo($"projects/{project.Id}");
    }

    private async Task RenameProjectAsync(ProjectSummary project, string name)
    {
        await projectService.RenameAsync(project.Id, name);
        CloseRow();
    }

    // A page that shows the deleted project or view leaves by itself when it hears of the change.
    private async Task DeleteProjectAsync(ProjectSummary project)
    {
        await projectService.DeleteAsync(project.Id);
        CloseRow();
    }

    private async Task AddViewAsync(string name)
    {
        var view = await viewService.CreateAsync(name);
        _isAddingView = false;

        navigation.NavigateTo($"cards/{view.Id}");
    }

    private async Task RenameViewAsync(View view, string name)
    {
        await viewService.RenameAsync(view.Id, name);
        CloseRow();
    }

    private async Task DeleteViewAsync(View view)
    {
        await viewService.DeleteAsync(view.Id);
        CloseRow();
    }

    // Something of the user's changed, here or on a page: the event comes from that code, so go back through the renderer.
    // An item that was added, ticked, starred, archived, moved or labelled changes the counts and nothing else of the
    // sidebar, wherever it was changed; an import, which makes projects and labels too, says so of its projects first.
    // Where the cards stand is nothing the sidebar shows.
    private void OnChanged(ChangeNotice notice)
    {
        if (notice.Kind is DataChange.CardsArranged) return;

        _ = InvokeAsync(async () =>
        {
            if (notice.Kind is not (DataChange.Items or DataChange.ItemCaptured)) _areRowsStale = true;

            await RefreshAsync();
            StateHasChanged();
        });
    }

    // Counts again, and reads the rows again when a change asked for that. A request that is the latest when its
    // answer is here has seen every change, so the rows are up to date then.
    private async Task RefreshAsync()
    {
        if (await _loads.BeginAsync() is not { } request) return;

        var areRowsRead = _areRowsStale;
        var projects = areRowsRead ? await projectService.GetProjectsAsync(DisposalToken) : _projects;
        var views = areRowsRead ? await viewService.GetViewsAsync(DisposalToken) : _views;
        var labelNames = areRowsRead ? await labelService.GetNamesAsync(DisposalToken) : _labelNames;
        var openCounts = await itemQueries.GetOpenCountsAsync(DisposalToken);

        if (!_loads.IsLatest(request)) return;

        _projects = projects;
        _views = views;
        _labelNames = labelNames;
        _openCounts = openCounts;
        _areRowsStale = false;
    }
}