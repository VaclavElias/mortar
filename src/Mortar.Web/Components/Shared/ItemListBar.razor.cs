namespace Mortar.Web.Components.Shared;

/// <summary>
/// The bar above a list of items that acts on the selected rows. The list owns the selection and hands it over;
/// the bar changes it, and tells the list when it did and when the items themselves changed.
/// </summary>
public partial class ItemListBar(ItemService itemService) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    /// <summary>
    /// The rows the list shows. Only they count: a filter hides rows, and nothing is done to what cannot be seen.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<Item> Items { get; set; }

    /// <summary>
    /// The ids of the selected rows: the list's own set, which the bar fills and empties.
    /// </summary>
    [Parameter, EditorRequired]
    public required HashSet<int> SelectedIds { get; set; }

    /// <summary>
    /// The projects the selected rows can be added to.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<Project> Projects { get; set; }

    /// <summary>
    /// Other rows are selected now, and the list draws them so.
    /// </summary>
    [Parameter]
    public EventCallback OnSelectionChanged { get; set; }

    /// <summary>
    /// The selected items were changed, and the list loads them again.
    /// </summary>
    [Parameter]
    public EventCallback OnItemsChanged { get; set; }

    private List<Item> Selected => Items.Where(item => SelectedIds.Contains(item.Id)).ToList();

    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }

    // Selects every shown row, or none when they all are.
    private async Task ToggleAllAsync()
    {
        var areAllSelected = Items.All(item => SelectedIds.Contains(item.Id));

        SelectedIds.Clear();

        if (!areAllSelected) SelectedIds.UnionWith(Items.Select(item => item.Id));

        await OnSelectionChanged.InvokeAsync();
    }

    private async Task ClearAsync()
    {
        SelectedIds.Clear();

        await OnSelectionChanged.InvokeAsync();
    }

    private async Task SetDoneAsync(bool isDone)
    {
        await itemService.SetDoneAsync(Ids(), isDone, _disposal.Token);
        await OnItemsChanged.InvokeAsync();
    }

    // Archived rows leave the list, or come back to theirs, so nothing stays selected.
    private async Task SetArchivedAsync(bool isArchived)
    {
        await itemService.SetArchivedAsync(Ids(), isArchived, _disposal.Token);
        SelectedIds.Clear();

        await OnItemsChanged.InvokeAsync();
    }

    private async Task AddToProjectAsync(Project project)
    {
        await itemService.AddToProjectAsync(Ids(), project.Id, _disposal.Token);
        await OnItemsChanged.InvokeAsync();
    }

    private List<int> Ids() => Selected.ConvertAll(item => item.Id);
}