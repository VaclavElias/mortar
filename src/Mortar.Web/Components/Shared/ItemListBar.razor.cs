using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// The bar above a list of items that acts on the selected rows. The list owns the selection and hands it over;
/// the bar changes it, and tells the list when it did and when the items themselves changed.
/// </summary>
public partial class ItemListBar(ItemService itemService, IJSRuntime js) : CancellableComponent
{
    private static readonly TimeSpan _copyResultShownFor = TimeSpan.FromSeconds(2);

    private CopyResult _copyResult;

    private enum CopyResult
    {
        None,
        Copied,
        Refused
    }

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

    private string CopyText => _copyResult switch
    {
        CopyResult.Copied => "Copied",
        CopyResult.Refused => "Could not copy",
        _ => "Copy"
    };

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
        await itemService.SetDoneAsync(Ids(), isDone, DisposalToken);
        await OnItemsChanged.InvokeAsync();
    }

    // Archived rows leave the list, or come back to theirs, so nothing stays selected.
    private async Task SetArchivedAsync(bool isArchived)
    {
        await itemService.SetArchivedAsync(Ids(), isArchived, DisposalToken);
        SelectedIds.Clear();

        await OnItemsChanged.InvokeAsync();
    }

    private async Task AddToProjectAsync(Project project)
    {
        await itemService.AddToProjectAsync(Ids(), project.Id, DisposalToken);
        await OnItemsChanged.InvokeAsync();
    }

    // Puts the selected rows on the clipboard as a Markdown list, in the order of the list. The browser's own function
    // is called by name, so there is no script file; a browser may refuse, and the button says so for a moment.
    private async Task CopyAsync()
    {
        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", DisposalToken, ItemMarkdown.ToList(Selected));
            _copyResult = CopyResult.Copied;
        }
        catch (JSDisconnectedException)
        {
            return;
        }
        catch (JSException)
        {
            _copyResult = CopyResult.Refused;
        }

        StateHasChanged();
        await Task.Delay(_copyResultShownFor, DisposalToken);

        _copyResult = CopyResult.None;
    }

    private List<int> Ids() => Selected.ConvertAll(item => item.Id);
}