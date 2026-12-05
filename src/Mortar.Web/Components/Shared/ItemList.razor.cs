using Microsoft.AspNetCore.Components;
using Mortar.Domain;
using Mortar.Services;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// A list of items with their done, star and archive actions, and optionally a box to add one.
/// The page says which items to show; the list reloads them after every change.
/// </summary>
public partial class ItemList : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private List<Item>? _items;
    private string _newTitle = "";

    [Inject]
    private ItemService ItemService { get; set; } = default!;

    /// <summary>
    /// Loads the items this list shows, such as <see cref="ItemService.GetInboxAsync"/>.
    /// </summary>
    [Parameter, EditorRequired]
    public Func<CancellationToken, Task<List<Item>>> Load { get; set; } = default!;

    /// <summary>
    /// Shows the box that adds an item to the inbox.
    /// </summary>
    [Parameter]
    public bool CanAdd { get; set; }

    /// <summary>
    /// What to show when there are no items.
    /// </summary>
    [Parameter]
    public RenderFragment? Empty { get; set; }

    protected override Task OnInitializedAsync() => ReloadAsync();

    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }

    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_newTitle)) return;

        await ItemService.CaptureAsync(_newTitle, _disposal.Token);
        _newTitle = "";

        await ReloadAsync();
    }

    private async Task ToggleDoneAsync(Item item)
    {
        await ItemService.SetDoneAsync(item.Id, !item.IsDone, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ToggleStarredAsync(Item item)
    {
        await ItemService.SetStarredAsync(item.Id, !item.IsStarred, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ToggleArchivedAsync(Item item)
    {
        await ItemService.SetArchivedAsync(item.Id, !item.IsArchived, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ReloadAsync() => _items = await Load(_disposal.Token);
}