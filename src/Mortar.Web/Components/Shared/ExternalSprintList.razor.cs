namespace Mortar.Web.Components.Shared;

/// <summary>
/// The sprints a project is linked to (<see cref="ExternalSprintQueries"/>), as a list under the project's items
/// or inside its card. It keeps which stories are opened; that is forgotten with the page.
/// </summary>
public partial class ExternalSprintList(ExternalSprintQueries queries) : CancellableComponent
{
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

    /// <summary>
    /// The stories whose tasks are shown. A card hands over its own, so that its header opens and closes them all.
    /// </summary>
    [Parameter]
    public OpenSubtasks Open { get; set; } = new();

    /// <summary>
    /// Told the stories that have tasks, after the sprints were read and after one was opened or closed.
    /// </summary>
    [Parameter]
    public EventCallback<IReadOnlyList<int>> OnSubtasksChanged { get; set; }

    // A row takes the density as a list's row or a card's item does.
    private string RowClass => IsOnCard ? $"{RowLook.CardRow} gap-2 pe-2 bg-1" : $"{RowLook.ListRow} pe-3 bg-1";

    // A task stands a step further in than its story, as a subtask does under its item.
    private string ChildRowClass => $"{RowClass} {(IsOnCard ? RowLook.CardStep : RowLook.ListStep)}";

    // The component is reused when the page goes from one project to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_shownProjectId == ProjectId) return;

        _shownProjectId = ProjectId;
        _load = queries.GetIsLinked(ProjectId) ? await queries.GetSprintsAsync(ProjectId, DisposalToken) : null;

        await TellSubtasksAsync();
    }

    private async Task LoadAsync()
    {
        _isLoading = true;

        _load = await queries.GetSprintsAfreshAsync(ProjectId, DisposalToken);

        _isLoading = false;

        await TellSubtasksAsync();
    }

    private static List<int> ParentsOf(ExternalSprint sprint) => sprint.Items.Where(item => item.ChildItems.Count > 0).Select(item => item.Id).ToList();

    private Task TellSubtasksAsync() => OnSubtasksChanged.InvokeAsync(_load?.Sprints.SelectMany(ParentsOf).ToList() ?? []);

    private Task ToggleAsync(int id)
    {
        Open.Toggle(id);

        return TellSubtasksAsync();
    }

    private Task ToggleAllAsync(ExternalSprint sprint)
    {
        Open.ToggleAll(ParentsOf(sprint));

        return TellSubtasksAsync();
    }
}