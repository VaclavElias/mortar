namespace Mortar.Web.Components.Shared;

/// <summary>
/// A list of items with their done, star, project, label and archive actions, and optionally a box to add one
/// and the labels to filter by. The page says which items to show; the list reloads them after every change.
/// The list owns the selection, and <see cref="ItemListBar"/> above the rows acts on it.
/// </summary>
public partial class ItemList(ItemService itemService, ProjectService projectService, LabelService labelService, LabelDrag labelDrag) : CancellableComponent
{
    private readonly HashSet<int> _selectedIds = [];

    private List<Item>? _items;
    private int? _openItemId;
    private List<Project> _projects = [];
    private List<Label> _labels = [];
    private int? _filterLabelId;
    private Label? _draggedLabel;
    private int? _dropItemId;
    private string _newTitle = "";
    private int _refusedTicks;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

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

    // The labels of a project shared with the user only to look at are not the user's to edit.
    private bool CanEditLabels => ProjectId is not { } projectId || _projects.Exists(project => project.Id == projectId && project.CanEdit);

    // A filter on a label that has since been deleted shows everything again.
    private List<Item> ShownItems => _items is null ? [] : _filterLabelId is { } labelId && _labels.Any(label => label.Id == labelId)
        ? _items.Where(item => item.Labels.Any(label => label.Id == labelId)).ToList()
        : _items;

    protected override async Task OnInitializedAsync()
    {
        labelService.Changed += OnChanged;
        itemService.Captured += OnChanged;
        labelDrag.Ended += OnSidebarDragEnded;

        await ReloadAsync();
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            labelService.Changed -= OnChanged;
            itemService.Captured -= OnChanged;
            labelDrag.Ended -= OnSidebarDragEnded;
        }

        base.Dispose(isDisposing);
    }

    // The list loads the new item when it hears of it, as it does one added from the sidebar.
    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_newTitle)) return;

        if (ProjectId is { } projectId)
        {
            await itemService.CaptureAsync(_newTitle, projectId, DisposalToken);
        }
        else
        {
            await itemService.CaptureAsync(_newTitle, DisposalToken);
        }

        _newTitle = "";
    }

    // A ticked item stays where it is until the list is next loaded, so a wrong tick is easy to undo.
    private async Task ToggleDoneAsync(Item item)
    {
        await itemService.SetDoneAsync(item.Id, !item.IsDone, DisposalToken);

        // Nothing was stored for a read-only user, and the browser has drawn the tick already: a new key draws the box again.
        if (IsReadOnly)
        {
            _refusedTicks++;
            return;
        }

        item.IsDone = !item.IsDone;
    }

    private async Task ToggleStarredAsync(Item item)
    {
        await itemService.SetStarredAsync(item.Id, !item.IsStarred, DisposalToken);
        await ReloadAsync();
    }

    private async Task ToggleArchivedAsync(Item item)
    {
        await itemService.SetArchivedAsync(item.Id, !item.IsArchived, DisposalToken);
        await ReloadAsync();
    }

    private async Task ToggleProjectAsync(Item item, Project project, bool isIn)
    {
        if (isIn)
        {
            await itemService.RemoveFromProjectAsync(item.Id, project.Id, DisposalToken);
        }
        else
        {
            await itemService.AddToProjectAsync(item.Id, project.Id, DisposalToken);
        }

        await ReloadAsync();
    }

    private async Task ToggleLabelAsync(Item item, Label label, bool isOn)
    {
        await itemService.SetLabelAsync(item.Id, label.Id, !isOn, DisposalToken);
        await ReloadAsync();
    }

    private void ToggleSelected(Item item)
    {
        if (!_selectedIds.Remove(item.Id)) _selectedIds.Add(item.Id);
    }

    private async Task CloseItemAsync()
    {
        _openItemId = null;

        await ReloadAsync();
    }

    private void EnterRow(Item item)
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
    private async Task DropLabelAsync(Item item)
    {
        if (_draggedLabel is not { } label)
        {
            _dropItemId = null;

            if (await labelDrag.DropAsync(item.Id, ProjectId, DisposalToken)) await ReloadAsync();

            return;
        }

        EndLabelDrag();

        await itemService.SetLabelAsync(item.Id, label.Id, true, DisposalToken);
        await ReloadAsync();
    }

    // A drag out of the sidebar ended there, on a row or nowhere: the row it was over is drawn plain again.
    private void OnSidebarDragEnded() => _ = InvokeAsync(() =>
    {
        _dropItemId = null;
        StateHasChanged();
    });

    // A label changed in the bar above the list, or an item was added, here or from the sidebar:
    // the event comes from that code, so go back through the renderer.
    private void OnChanged() => _ = InvokeAsync(async () =>
    {
        await ReloadAsync();
        StateHasChanged();
    });

    private async Task ReloadAsync()
    {
        _projects = await projectService.GetProjectsAsync(DisposalToken);
        _labels = await labelService.GetLabelsAsync(DisposalToken);
        _items = await Load(DisposalToken);

        // A row that has left the list is not selected any more.
        _selectedIds.IntersectWith(_items.Select(item => item.Id));
    }
}