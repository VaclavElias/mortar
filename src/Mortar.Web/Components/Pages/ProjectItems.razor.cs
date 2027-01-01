using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// One project: its top row (<see cref="ProjectHeader"/>) and its items. The header and the sidebar change the project
/// through the service, and the page follows what changes there.
/// </summary>
public partial class ProjectItems(ProjectService projectService, ItemQueries itemQueries, ViewService viewService, ExternalSprintQueries sprintQueries, ChangeNotifier changes, NavigationManager navigation) : CancellableComponent
{
    private ProjectSummary? _project;
    private List<View> _views = [];
    private bool _isMissing;

    [Parameter]
    public int ProjectId { get; set; }

    protected override void OnInitialized() => changes.Changed += OnChanged;

    // The page instance is reused when the address changes from one project to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_project?.Id == ProjectId) return;

        _project = await projectService.GetAsync(ProjectId, DisposalToken);
        _isMissing = _project is null;
        _views = await viewService.GetViewsAsync(DisposalToken);
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing) changes.Changed -= OnChanged;

        base.Dispose(isDisposing);
    }

    private Task<List<ItemSummary>> LoadItemsAsync(CancellationToken token) => itemQueries.GetProjectItemsAsync(ProjectId, token);

    // The project or a view changed, in the header or in the sidebar: the event comes from that code, so go back through
    // the renderer. A project that was here and is gone was deleted, and the page leaves for the inbox.
    private void OnChanged(ChangeNotice notice)
    {
        if (notice.Kind is DataChange.Projects or DataChange.Views) _ = InvokeAsync(FollowAsync);
    }

    private async Task FollowAsync()
    {
        var project = await projectService.GetAsync(ProjectId, DisposalToken);

        if (project is null && _project is not null)
        {
            navigation.NavigateTo("inbox");
            return;
        }

        _project = project;
        _isMissing = project is null;
        _views = await viewService.GetViewsAsync(DisposalToken);

        StateHasChanged();
    }
}