namespace Mortar.Web.Components.Shared;

/// <summary>
/// The bar above a list of items that acts on the selected rows. The list owns the selection and hands it over;
/// the bar changes it, and tells the list when it did and when the items themselves changed. An action says how
/// many items it changed and how many it passed over, and the bar says so when it passed any over.
/// </summary>
public partial class ItemListBar(ItemService itemService, ItemPlacementService placementService) : CancellableComponent
{
    private const string PassedOverMeaning = "An item is left as it was when it is gone, when it is yours only to look at, or when it cannot go to that project: an item stays among its owner's projects.";

    private string? _note;
    private List<int> _noteSelection = [];

    /// <summary>
    /// The rows the list shows. Only they count: a filter hides rows, and nothing is done to what cannot be seen.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<ItemSummary> Items { get; set; }

    /// <summary>
    /// The ids of the selected rows: the list's own set, which the bar fills and empties.
    /// </summary>
    [Parameter, EditorRequired]
    public required HashSet<int> SelectedIds { get; set; }

    /// <summary>
    /// The user's projects, of which the bar offers those that can hold a selected row.
    /// </summary>
    [Parameter, EditorRequired]
    public required List<ProjectSummary> Projects { get; set; }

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

    private List<ItemSummary> Selected => Items.Where(item => SelectedIds.Contains(item.Id)).ToList();

    // What the last action said belongs to the rows it was done to: with other rows selected it is not said any more.
    protected override void OnParametersSet()
    {
        if (_note is not null && !SelectedIds.SetEquals(_noteSelection)) _note = null;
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
        var result = await itemService.SetDoneAsync(Ids(), isDone);

        await OnItemsChanged.InvokeAsync();
        Say(result);
    }

    // Archived rows leave the list, or come back to theirs, so nothing stays selected.
    private async Task SetArchivedAsync(bool isArchived)
    {
        var result = await itemService.SetArchivedAsync(Ids(), isArchived);
        SelectedIds.Clear();

        await OnItemsChanged.InvokeAsync();
        Say(result);
    }

    private async Task AddToProjectAsync(ProjectSummary project)
    {
        var result = await placementService.AddToProjectAsync(Ids(), project.Id);

        await OnItemsChanged.InvokeAsync();
        Say(result);
    }

    // Says what an action passed over, once the list is loaded again: a row that is gone has left the selection
    // by then, and the note stays until the user selects other rows. With nothing passed over the rows say it all.
    private void Say(ItemsChangeResult result)
    {
        _note = result.PassedOver == 0
            ? null
            : $"{result.Changed} changed, {result.PassedOver} left as {(result.PassedOver == 1 ? "it was" : "they were")}";

        _noteSelection = [.. SelectedIds];
    }

    private List<int> Ids() => Selected.ConvertAll(item => item.Id);
}