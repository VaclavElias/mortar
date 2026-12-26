namespace Mortar.Web.Components.Shared;

/// <summary>
/// A list of items, each an <see cref="ItemRow"/>, and optionally a box to add one
/// and the labels to filter by. The page says which items to show; the list reloads them after every change.
/// The list owns the selection, and <see cref="ItemListBar"/> above the rows acts on it.
/// </summary>
public partial class ItemList(ItemService itemService, ItemPlacementService placementService, ProjectService projectService, LabelService labelService, ChangeNotifier changes, LabelDrag labelDrag) : CancellableComponent
{
    private readonly HashSet<int> _selectedIds = [];

    private List<ItemSummary>? _items;
    private int? _openItemId;
    private List<ProjectSummary> _projects = [];
    private List<Label> _labels = [];
    private int? _filterLabelId;
    private Label? _draggedLabel;
    private int? _dropItemId;
    private string _newText = "";

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// Loads the items this list shows, such as <see cref="ItemQueries.GetInboxAsync"/>.
    /// </summary>
    [Parameter, EditorRequired]
    public Func<CancellationToken, Task<List<ItemSummary>>> Load { get; set; } = default!;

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
    /// The rows say the day their item was archived and not the day it was added, for the archive, whose list
    /// is in that order.
    /// </summary>
    [Parameter]
    public bool ShowsArchivedDay { get; set; }

    /// <summary>
    /// What to show when there are no items.
    /// </summary>
    [Parameter]
    public RenderFragment? Empty { get; set; }

    // The labels of the project this list shows, or of the inbox.
    private List<Label> OwnLabels => _labels.Where(label => ProjectId is { } projectId ? label.ProjectId == projectId : label.Project is { IsInbox: true }).ToList();

    // The labels of a project shared with the user only to look at are not the user's to edit.
    private bool CanEditLabels => ProjectId is not { } projectId || _projects.Exists(project => project.Id == projectId && project.CanEdit);

    // A filter on a label that has since been deleted shows everything again.
    private List<ItemSummary> ShownItems => _items is null ? [] : _filterLabelId is { } labelId && _labels.Any(label => label.Id == labelId)
        ? _items.Where(item => item.Labels.Any(label => label.Id == labelId)).ToList()
        : _items;

    protected override async Task OnInitializedAsync()
    {
        changes.Changed += OnChanged;
        labelDrag.Ended += OnSidebarDragEnded;

        await ReloadAsync();
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            changes.Changed -= OnChanged;
            labelDrag.Ended -= OnSidebarDragEnded;
        }

        base.Dispose(isDisposing);
    }

    // The list loads the new item when it hears of it, as it does one added from the sidebar.
    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_newText)) return;

        if (ProjectId is { } projectId)
        {
            await itemService.CaptureAsync(_newText, projectId);
        }
        else
        {
            await itemService.CaptureAsync(_newText);
        }

        _newText = "";
    }

    private void ToggleSelected(ItemSummary item)
    {
        if (!_selectedIds.Remove(item.Id)) _selectedIds.Add(item.Id);
    }

    // A ticked row shows what was stored, and stays where it is until the list is next loaded.
    private void ApplyTick(ItemDoneResult result)
    {
        if (_items is null || result.IsDone is not { } isDone) return;

        var index = _items.FindIndex(item => item.Id == result.ItemId);

        if (index >= 0) _items[index] = _items[index] with { IsDone = isDone };
    }

    private async Task CloseItemAsync()
    {
        _openItemId = null;

        await ReloadAsync();
    }

    private void EnterRow(ItemSummary item)
    {
        if (_draggedLabel is not null || labelDrag.IsDragging) _dropItemId = item.Id;
    }

    private void EndLabelDrag()
    {
        _draggedLabel = null;
        _dropItemId = null;
    }

    // A chip from the bar above is one label; a row of the sidebar is a name, and the label of that name
    // in this list's project goes on, or in the item's own projects when the list shows several.
    private async Task DropLabelAsync(ItemSummary item)
    {
        if (_draggedLabel is not { } label)
        {
            _dropItemId = null;

            if (await labelDrag.DropAsync(item.Id, ProjectId)) await ReloadAsync();

            return;
        }

        EndLabelDrag();

        await placementService.SetLabelAsync(item.Id, label.Id, true);
        await ReloadAsync();
    }

    // A drag out of the sidebar ended there, on a row or nowhere: the row it was over is drawn plain again.
    private void OnSidebarDragEnded() => _ = InvokeAsync(() =>
    {
        _dropItemId = null;
        StateHasChanged();
    });

    // A label changed in the bar above the list, an item was added, here or from the sidebar, or one was changed in
    // a dialog of the shell's: the event comes from that code, so go back through the renderer. Any other change to
    // an item that exists is not a reason to load: the row that made it says so itself, and a ticked item keeps its place.
    private void OnChanged(DataChange change)
    {
        if (change is not (DataChange.Labels or DataChange.ItemCaptured or DataChange.ItemsElsewhere)) return;

        _ = InvokeAsync(async () =>
        {
            await ReloadAsync();
            StateHasChanged();
        });
    }

    private async Task ReloadAsync()
    {
        _projects = await projectService.GetProjectsAsync(DisposalToken);
        _labels = await labelService.GetLabelsAsync(DisposalToken);
        _items = await Load(DisposalToken);

        // A row that has left the list is not selected any more.
        _selectedIds.IntersectWith(_items.Select(item => item.Id));
    }
}