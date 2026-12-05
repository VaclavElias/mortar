namespace Mortar.Web.Components.Pages;

/// <summary>
/// Every project as a card with its items. An item is dragged from one card to another to move it,
/// and a card's add button opens a box that captures straight into that project.
/// </summary>
public partial class Cards(ProjectService projectService, ItemService itemService) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    // The cards whose add box is open, by project id, each with what is typed in it. Several can be open at once.
    private readonly Dictionary<int, string> _newTitles = [];
    private readonly Dictionary<int, ElementReference> _titleInputs = [];

    private List<Project>? _projects;
    private (Item Item, Project From)? _dragged;
    private int? _dropProjectId;
    private int? _focusProjectId;

    protected override Task OnInitializedAsync() => ReloadAsync();

    // An add box exists only after the render that follows its button, so it is focused here.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusProjectId is not { } projectId) return;

        _focusProjectId = null;

        if (_titleInputs.TryGetValue(projectId, out var input))
        {
            await input.FocusAsync();
        }
    }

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

        await itemService.MoveToProjectAsync(item.Id, from.Id, target.Id, _disposal.Token);
        await ReloadAsync();
    }

    private void ToggleAdding(Project project)
    {
        if (_newTitles.Remove(project.Id))
        {
            _titleInputs.Remove(project.Id);
            return;
        }

        _newTitles[project.Id] = "";
        _focusProjectId = project.Id;
    }

    private void CloseOnEscape(string key, Project project)
    {
        if (key == "Escape" && _newTitles.ContainsKey(project.Id)) ToggleAdding(project);
    }

    // The box stays open after an item is added, ready for the next one.
    private async Task AddAsync(Project project)
    {
        if (!_newTitles.TryGetValue(project.Id, out var title) || string.IsNullOrWhiteSpace(title)) return;

        await itemService.CaptureAsync(title, project.Id, _disposal.Token);
        _newTitles[project.Id] = "";

        await ReloadAsync();
    }

    // A ticked item stays where it is until the cards are next loaded, so a wrong tick is easy to undo.
    private async Task ToggleDoneAsync(Item item)
    {
        await itemService.SetDoneAsync(item.Id, !item.IsDone, _disposal.Token);
        item.IsDone = !item.IsDone;
    }

    private async Task ArchiveAsync(Item item)
    {
        await itemService.SetArchivedAsync(item.Id, true, _disposal.Token);
        await ReloadAsync();
    }

    private async Task ReloadAsync() => _projects = await projectService.GetBoardAsync(_disposal.Token);
}