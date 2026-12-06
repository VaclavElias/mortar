namespace Mortar.Web.Components.Shared;

/// <summary>
/// A list of items with their done, star, project, label and archive actions, and optionally a box to add one
/// and the labels to filter by. The page says which items to show; the list reloads them after every change.
/// </summary>
public partial class ItemList(ItemService itemService, ProjectService projectService, LabelService labelService) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();
    private readonly HashSet<int> _selectedIds = [];

    private List<Item>? _items;
    private int? _openItemId;
    private List<Project> _projects = [];
    private List<Label> _labels = [];
    private int? _filterLabelId;
    private Label? _draggedLabel;
    private int? _dropItemId;
    private string _newTitle = "";

    /// <summary>
    /// Loads the items this list shows, such as <see cref="ItemService.GetInboxAsync"/>.
    /// </summary>
    [Parameter, EditorRequired]
    public Func<CancellationToken, Task<List<Item>>> Load { get; set; } = default!;

    /// <summary>
    /// Shows the box that adds an item: to <see cref="ProjectId"/> when it is set, otherwise to the inbox.
    /// </summary>
    [Parameter]
    public bool CanAdd { get; set; }

    /// <summary>
    /// The project this list shows, when it shows one. Its own chip is left off the rows.
    /// </summary>
    [Parameter]
    public int? ProjectId { get; set; }

    /// <summary>
    /// Shows the labels of <see cref="ProjectId"/>, or of the inbox without one, above the list:
    /// a click on one filters the list by it, and they are edited there.
    /// </summary>
    [Parameter]
    public bool CanFilter { get; set; }

    /// <summary>
    /// What to show when there are no items.
    /// </summary>
    [Parameter]
    public RenderFragment? Empty { get; set; }

    // The labels of the project this list shows, or of the inbox.
    private List<Label> OwnLabels => _labels.Where(label => ProjectId is { } projectId ? label.ProjectId == projectId : label.Project is { IsInbox: true }).ToList();

    // A filter on a label that has since been deleted shows everything again.
    private List<Item> ShownItems => _items is null ? [] : _filterLabelId is { } labelId && _labels.Any(label => label.Id == labelId)
        ? _items.Where(item => item.Labels.Any(label => label.Id == labelId)).ToList()
        : _items;

    // Only a row that is shown counts as selected: a filter hides rows, and nothing is done to what cannot be seen.
    private List<Item> SelectedItems => ShownItems.Where(item => _selectedIds.Contains(item.Id)).ToList();

    protected override async Task OnInitializedAsync()
    {
        labelService.Changed += OnLabelsChanged;

        await ReloadAsync();
    }

    public void Dispose()
    {
        labelService.Changed -= OnLabelsChanged;

        _disposal.Cancel();
        _disposal.Dispose();
    }

    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_newTitle)) return;

        if (ProjectId is { } projectId)
        {
            await itemService.CaptureAsync(_newTitle, projectId, _disposal.Token);
        }
        else
        {
            await itemService.CaptureAsync(_newTitle, _disposal.Token);
        }

        _newTitle = "";

        await ReloadAsync();
    }

    // A ticked item stays where it is until the list is next loaded, so a wrong tick is easy to undo.
    private async Task ToggleDoneAsync(Item item)
    {
        await itemService.SetDoneAsync(item.Id, !item.IsDone, _disposal.Token);
        item.IsDone = !item.IsDone;
    }

    private async Task ToggleStarredAsync(Item item)
    {
        await itemService.SetStarredAsync(item.Id, !item.IsStarred, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ToggleArchivedAsync(Item item)
    {
        await itemService.SetArchivedAsync(item.Id, !item.IsArchived, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ToggleProjectAsync(Item item, Project project, bool isIn)
    {
        if (isIn)
        {
            await itemService.RemoveFromProjectAsync(item.Id, project.Id, _disposal.Token);
        }
        else
        {
            await itemService.AddToProjectAsync(item.Id, project.Id, _disposal.Token);
        }

        await ReloadAsync();
    }

    private async Task ToggleLabelAsync(Item item, Label label, bool isOn)
    {
        await itemService.SetLabelAsync(item.Id, label.Id, !isOn, _disposal.Token);
        await ReloadAsync();
    }

    private void ToggleSelected(Item item)
    {
        if (!_selectedIds.Remove(item.Id)) _selectedIds.Add(item.Id);
    }

    // Selects every shown row, or none when they all are.
    private void ToggleAll()
    {
        var shown = ShownItems;
        var areAllSelected = shown.All(item => _selectedIds.Contains(item.Id));

        _selectedIds.Clear();

        if (!areAllSelected) _selectedIds.UnionWith(shown.Select(item => item.Id));
    }

    private async Task SetSelectedDoneAsync(bool isDone)
    {
        await itemService.SetDoneAsync(SelectedIds(), isDone, _disposal.Token);
        await ReloadAsync();
    }

    // Archived rows leave the list, or come back to theirs, so nothing stays selected.
    private async Task SetSelectedArchivedAsync(bool isArchived)
    {
        await itemService.SetArchivedAsync(SelectedIds(), isArchived, _disposal.Token);
        _selectedIds.Clear();

        await ReloadAsync();
    }

    private async Task AddSelectedToProjectAsync(Project project)
    {
        await itemService.AddToProjectAsync(SelectedIds(), project.Id, _disposal.Token);
        await ReloadAsync();
    }

    private List<int> SelectedIds() => SelectedItems.Select(item => item.Id).ToList();

    private async Task CloseItemAsync()
    {
        _openItemId = null;

        await ReloadAsync();
    }

    private void EnterRow(Item item)
    {
        if (_draggedLabel is not null) _dropItemId = item.Id;
    }

    private void EndLabelDrag()
    {
        _draggedLabel = null;
        _dropItemId = null;
    }

    private async Task DropLabelAsync(Item item)
    {
        if (_draggedLabel is not { } label) return;

        EndLabelDrag();

        await itemService.SetLabelAsync(item.Id, label.Id, true, _disposal.Token);
        await ReloadAsync();
    }

    // A label changed in the bar above the list: the event comes from that code, so go back through the renderer.
    private void OnLabelsChanged() => _ = InvokeAsync(async () =>
    {
        await ReloadAsync();
        StateHasChanged();
    });

    private async Task ReloadAsync()
    {
        _projects = await projectService.GetProjectsAsync(_disposal.Token);
        _labels = await labelService.GetLabelsAsync(_disposal.Token);
        _items = await Load(_disposal.Token);

        // A row that has left the list is not selected any more.
        _selectedIds.IntersectWith(_items.Select(item => item.Id));
    }
}