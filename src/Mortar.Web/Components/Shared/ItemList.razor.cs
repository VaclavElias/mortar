namespace Mortar.Web.Components.Shared;

/// <summary>
/// A list of items, each an <see cref="ItemRow"/>, and optionally a box to add one
/// and the labels to filter by. The page says which items to show. The list reads them again after every change,
/// one made here or one <see cref="ChangeNotifier"/> says, and takes the answer in place (<see cref="ListedItems"/>):
/// a row keeps its place, and one whose item left the list goes.
/// The list owns the selection, and <see cref="ItemListBar"/> above the rows acts on it.
/// </summary>
public partial class ItemList(ItemService itemService, ItemPlacementService placementService, ProjectService projectService, LabelService labelService, ChangeNotifier changes, LabelDrag labelDrag) : CancellableComponent
{
    private readonly HashSet<int> _selectedIds = [];
    private readonly ListedItems _listed = new();
    private readonly LatestRequest _loads = new();
    private readonly OpenSubtasks _subtasks = new();
    private bool _isLoadedOnce;
    private string? _refusal;

    // The items that came from elsewhere while the user was typing or dragging here: they wait to be asked for.
    private readonly HashSet<int> _heldIds = [];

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
    /// Says of an item whether its subtasks are shown as the list is first loaded, as a search does for an item
    /// it found by a word of a subtask. After that the user opens and closes them.
    /// </summary>
    [Parameter]
    public Func<ItemSummary, bool>? OpensSubtasks { get; set; }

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
    private IReadOnlyList<ItemSummary> ShownItems => _filterLabelId is { } labelId && _labels.Any(label => label.Id == labelId)
        ? _listed.Items.Where(item => item.Labels.Any(label => label.Id == labelId)).ToList()
        : _listed.Items;

    // While something is typed in the add box or a label is dragged onto a row, a row that came in would move
    // what is under the user's hand.
    private bool IsBusy => _draggedLabel is not null || labelDrag.IsDragging || !string.IsNullOrWhiteSpace(_newText);

    protected override async Task OnInitializedAsync()
    {
        changes.Changed += OnChanged;
        labelDrag.Ended += OnSidebarDragEnded;

        await RefreshAsync();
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

    // The list loads the new item when it hears of it, as it does one added from the sidebar. The box is emptied
    // in the browser as its form is sent (wwwroot/boxes.js) and not here: an answer that emptied it would take
    // with it what was typed meanwhile, which is the next item's. Enter pressed twice adds one item, the second
    // finding the box empty.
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
    }

    private void ToggleSelected(ItemSummary item)
    {
        if (!_selectedIds.Remove(item.Id)) _selectedIds.Add(item.Id);
    }

    // A ticked row shows what was stored at once, and stays where it is for as long as the list is shown.
    private void ApplyTick(ItemDoneResult result) => _listed.Apply(result);

    private async Task CloseItemAsync()
    {
        _openItemId = null;

        await RefreshAsync();
    }

    // What was held back comes in, where a fresh list would have it.
    private Task ShowWaitingAsync()
    {
        _heldIds.Clear();

        return RefreshAsync();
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

            if (await labelDrag.DropAsync(item.Id, ProjectId)) await RefreshAsync();

            return;
        }

        EndLabelDrag();

        await placementService.SetLabelAsync(item.Id, label.Id, true);
        await RefreshAsync();
    }

    // A drag out of the sidebar ended there, on a row or nowhere: the row it was over is drawn plain again.
    private void OnSidebarDragEnded() => _ = InvokeAsync(() =>
    {
        _dropItemId = null;
        StateHasChanged();
    });

    // An item was added or changed, here, in the sidebar or in a dialog of the shell's, or a label or a project
    // was, which the rows show and which decide what the user sees: the event comes from that code, so go back
    // through the renderer. What comes from elsewhere while the user is typing or dragging here is held back.
    private void OnChanged(ChangeNotice notice)
    {
        if (notice.Kind is not (DataChange.Items or DataChange.ItemCaptured or DataChange.Labels or DataChange.Projects)) return;

        _ = InvokeAsync(async () =>
        {
            if (notice.IsFromElsewhere && IsBusy) _heldIds.UnionWith(notice.ItemIds);

            await RefreshAsync();
            StateHasChanged();
        });
    }

    // Reads again what the list shows and takes it in place. A change is often asked about twice at once, by its
    // notice and by the row that made it, which is one load; and of two loads that overlap, the later one's
    // answer is the one taken in.
    private async Task RefreshAsync()
    {
        if (await _loads.BeginAsync() is not { } request) return;

        var projects = await projectService.GetProjectsAsync(DisposalToken);
        var labels = await labelService.GetLabelsAsync(DisposalToken);
        var items = await Load(DisposalToken);

        if (!_loads.IsLatest(request)) return;

        // Only the first load opens subtasks by itself: what the user closed stays closed.
        if (OpensSubtasks is { } opens && !_isLoadedOnce)
        {
            foreach (var item in items.Where(opens))
            {
                _subtasks.Show(item.Id);
            }
        }

        _isLoadedOnce = true;
        _projects = projects;
        _labels = labels;
        _listed.Take(items, _heldIds);

        // A row that has left the list is not selected any more.
        _selectedIds.IntersectWith(_listed.Items.Select(item => item.Id));
    }
}