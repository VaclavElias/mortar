namespace Mortar.Web.Components.Shared;

/// <summary>
/// The sprints a project is linked to (<see cref="ExternalSprintQueries"/>), as a list under the project's items
/// or inside its card. It keeps which stories are opened; that is forgotten with the page.
/// </summary>
public partial class ExternalSprintList(ExternalSprintQueries queries) : CancellableComponent
{
    private readonly HashSet<int> _open = [];
    private ExternalLoad? _load;
    private bool _isLoading;
    private int? _shownProjectId;

    [Parameter, EditorRequired]
    public int ProjectId { get; set; }

    /// <summary>
    /// Whether it stands inside a project's card, where a row is a card's item and there is less room.
    /// </summary>
    [Parameter]
    public bool IsOnCard { get; set; }

    // A row takes the density as a list's row or a card's item does.
    private string RowClass => IsOnCard
        ? "card-item d-flex align-items-start md:align-items-center gap-2 ps-3 pe-2 py-1 rounded-3 bg-1"
        : "item-row d-flex align-items-start md:align-items-center gap-3 ps-3 pe-3 py-1 rounded-3 bg-1";

    // The component is reused when the page goes from one project to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_shownProjectId == ProjectId) return;

        _shownProjectId = ProjectId;
        _open.Clear();
        _load = queries.GetIsLinked(ProjectId) ? await queries.GetSprintsAsync(ProjectId, DisposalToken) : null;
    }

    private async Task LoadAsync()
    {
        _isLoading = true;

        _load = await queries.GetSprintsAfreshAsync(ProjectId, DisposalToken);

        _isLoading = false;
    }

    private void Toggle(int id)
    {
        if (!_open.Remove(id)) _open.Add(id);
    }

    private bool AreAllOpen(ExternalSprint sprint) => sprint.Items.Where(item => item.ChildItems.Count > 0).All(item => _open.Contains(item.Id));

    private void ToggleAll(ExternalSprint sprint)
    {
        var parents = sprint.Items.Where(item => item.ChildItems.Count > 0).Select(item => item.Id).ToList();

        if (AreAllOpen(sprint))
        {
            _open.ExceptWith(parents);
        }
        else
        {
            _open.UnionWith(parents);
        }
    }
}