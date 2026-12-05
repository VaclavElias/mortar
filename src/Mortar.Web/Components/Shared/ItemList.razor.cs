namespace Mortar.Web.Components.Shared;

/// <summary>
/// A list of items with their done, star and archive actions, and optionally a box to add one.
/// The page says which items to show; the list reloads them after every change.
/// </summary>
public partial class ItemList(ItemService itemService, ProjectService projectService) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private List<Item>? _items;
    private List<Project> _projects = [];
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

    private async Task ReloadAsync()
    {
        _projects = await projectService.GetProjectsAsync(_disposal.Token);
        _items = await Load(_disposal.Token);
    }
}