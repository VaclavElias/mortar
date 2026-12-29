namespace Mortar.Web.Components.Shared;

/// <summary>
/// A dialog that captures an item into the inbox or a project, from whatever page is shown. Whoever shows it
/// takes it away when <see cref="OnClosed"/> is raised; the new item reaches the pages as <see cref="DataChange.ItemCaptured"/>.
/// </summary>
public partial class NewItemDialog(ItemService itemService, ProjectService projectService, NavigationManager navigation) : CancellableComponent
{
    private const string ProjectPagePrefix = "projects/";

    private ModalDialog? _dialog;
    private List<ProjectSummary> _projects = [];
    private int? _projectId;
    private string _text = "";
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

    private void SetText(string? text) => _text = (text ?? "").ReplaceLineEndings(" ");

    // A second Enter while the first is being stored adds nothing.
    private async Task AddAsync()
    {
        if (_isAdding || string.IsNullOrWhiteSpace(_text)) return;

        _isAdding = true;

        if (_projectId is { } projectId)
        {
            await itemService.CaptureAsync(_text, projectId);
        }
        else
        {
            await itemService.CaptureAsync(_text);
        }

        await CloseAsync();
    }

    private Task CloseAsync() => _dialog?.CloseAsync() ?? Task.CompletedTask;
}