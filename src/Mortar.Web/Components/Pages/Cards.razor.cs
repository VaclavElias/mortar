using Microsoft.AspNetCore.Components.Web;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The projects as cards with their items: all of them, or those of one view. An item is dragged from one card
/// to another to move it, and a card's add button opens a box that captures straight into that project.
/// </summary>
public partial class Cards(ProjectService projectService, ItemService itemService, ViewService viewService, UserSettingsService settingsService, NavigationManager navigation) : ComponentBase, IDisposable
{
    private static readonly (CardLabelDisplay Display, string Text)[] _labelDisplays =
    [
        (CardLabelDisplay.None, "Hidden"),
        (CardLabelDisplay.Below, "Names, under the title"),
        (CardLabelDisplay.Inline, "Names, beside the title"),
        (CardLabelDisplay.Dots, "Coloured dots")
    ];

    private readonly CancellationTokenSource _disposal = new();

    // The cards whose add box is open, by project id, each with what is typed in it. Several can be open at once.
    private readonly Dictionary<int, string> _newTitles = [];
    private readonly Dictionary<int, ElementReference> _titleInputs = [];

    private List<Project>? _projects;
    private (Item Item, Project From)? _dragged;
    private int? _dropProjectId;
    private int? _focusProjectId;
    private int? _openItemId;

    private List<View> _views = [];
    private List<Project> _allProjects = [];
    private View? _view;
    private bool _isLoaded;
    private int? _loadedViewId;
    private CardLabelDisplay _labelDisplay;

    // One name box serves both "New view" and "Rename": only one of them is open at a time.
    private bool _isAddingView;
    private bool _isRenamingView;
    private bool _isConfirmingDeleteView;
    private bool _focusViewName;
    private string _viewName = "";
    private ElementReference _viewNameInput;

    /// <summary>
    /// The view whose projects are shown; without one, every project.
    /// </summary>
    [Parameter]
    public int? ViewId { get; set; }

    private bool IsViewMissing => _isLoaded && ViewId is not null && _view is null;

    protected override void OnInitialized()
    {
        projectService.Changed += OnChanged;
        viewService.Changed += OnChanged;
    }

    // The page instance is reused when the address changes from one view to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_isLoaded && _loadedViewId == ViewId) return;

        _isAddingView = false;
        _isRenamingView = false;
        _isConfirmingDeleteView = false;

        await ReloadAsync();
    }

    // A box exists only after the render that follows its button, so it is focused here.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusViewName)
        {
            _focusViewName = false;
            await _viewNameInput.FocusAsync();
        }

        if (_focusProjectId is not { } projectId) return;

        _focusProjectId = null;

        if (_titleInputs.TryGetValue(projectId, out var input))
        {
            await input.FocusAsync();
        }
    }

    public void Dispose()
    {
        projectService.Changed -= OnChanged;
        viewService.Changed -= OnChanged;

        _disposal.Cancel();
        _disposal.Dispose();
    }

    private void StartAddingView()
    {
        _viewName = "";
        _isAddingView = true;
        _isRenamingView = false;
        _focusViewName = true;
    }

    private void StartRenamingView()
    {
        _viewName = _view?.Name ?? "";
        _isRenamingView = true;
        _isAddingView = false;
        _focusViewName = true;
    }

    private void CancelViewName()
    {
        _isAddingView = false;
        _isRenamingView = false;
    }

    private async Task SaveViewNameAsync()
    {
        if (string.IsNullOrWhiteSpace(_viewName)) return;

        if (_isRenamingView && _view is not null)
        {
            await viewService.RenameAsync(_view.Id, _viewName, _disposal.Token);
            CancelViewName();

            await ReloadAsync();
            return;
        }

        var view = await viewService.CreateAsync(_viewName, _disposal.Token);
        CancelViewName();

        navigation.NavigateTo($"cards/{view.Id}");
    }

    // The view is gone after this, and OnChanged leaves for all the cards.
    private async Task DeleteViewAsync()
    {
        if (_view is null) return;

        await viewService.DeleteAsync(_view.Id, _disposal.Token);
    }

    // OnChanged loads the cards again.
    private async Task ToggleViewProjectAsync(Project project, bool isIn)
    {
        if (_view is null) return;

        await viewService.SetProjectAsync(_view.Id, project.Id, !isIn, _disposal.Token);
    }

    // A project or a view changed, here or in the sidebar: the event comes from that code, so go back through
    // the renderer. A view that was here and is gone was deleted, and the page leaves for all the cards.
    private void OnChanged() => _ = InvokeAsync(async () =>
    {
        if (_view is { } shown)
        {
            var views = await viewService.GetViewsAsync(_disposal.Token);

            if (views.All(view => view.Id != shown.Id))
            {
                navigation.NavigateTo("cards");
                return;
            }
        }

        await ReloadAsync();
        StateHasChanged();
    });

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

    // A title is a span with the role of a button, so that Firefox can start a drag from it; it answers to a button's keys.
    private void OpenOnKey(KeyboardEventArgs args, Item item)
    {
        if (args.Key is "Enter" or " ") _openItemId = item.Id;
    }

    private async Task CloseItemAsync()
    {
        _openItemId = null;

        await ReloadAsync();
    }

    private async Task SetLabelDisplayAsync(CardLabelDisplay display)
    {
        await settingsService.SetCardLabelsAsync(display, _disposal.Token);
        _labelDisplay = display;
    }

    private async Task ReloadAsync()
    {
        _labelDisplay = (await settingsService.GetAsync(_disposal.Token)).CardLabels;
        _views = await viewService.GetViewsAsync(_disposal.Token);
        _view = _views.SingleOrDefault(view => view.Id == ViewId);

        // The list a view's projects are picked from; a view that is gone shows no cards at all.
        _allProjects = _view is null ? [] : await projectService.GetProjectsAsync(_disposal.Token);
        _projects = ViewId is not null && _view is null ? [] : await projectService.GetBoardAsync(ViewId, _disposal.Token);

        _loadedViewId = ViewId;
        _isLoaded = true;
    }
}