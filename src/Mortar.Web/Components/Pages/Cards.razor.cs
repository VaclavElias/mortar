namespace Mortar.Web.Components.Pages;

/// <summary>
/// Every project as a card with its open items. An item is dragged from one card to another to move it.
/// </summary>
public partial class Cards : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private List<Project>? _projects;
    private (Item Item, Project From)? _dragged;
    private int? _dropProjectId;

    [Inject]
    private ProjectService ProjectService { get; set; } = default!;

    [Inject]
    private ItemService ItemService { get; set; } = default!;

    protected override Task OnInitializedAsync() => ReloadAsync();

    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }

    // The dragged item is remembered here, on the circuit: the browser's own drag data is not needed.
    private void StartDrag(Item item, Project from) => _dragged = (item, from);

    private void EnterCard(Project project)
    {
        if (_dragged is not null) _dropProjectId = project.Id;
    }

    private void EndDrag()
    {
        _dragged = null;
        _dropProjectId = null;
    }

    private async Task DropAsync(Project target)
    {
        if (_dragged is not var (item, from)) return;

        EndDrag();

        if (from.Id == target.Id) return;

        await ItemService.MoveToProjectAsync(item.Id, from.Id, target.Id, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ToggleDoneAsync(Item item)
    {
        await ItemService.SetDoneAsync(item.Id, !item.IsDone, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ReloadAsync() => _projects = await ProjectService.GetBoardAsync(_disposal.Token);
}