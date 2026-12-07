using Microsoft.AspNetCore.Components.Web;
using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The projects as cards with their items: all of them, or those of one view. An item is dragged from one card
/// to another to move it, and a card's add button opens a box that captures straight into that project.
/// The top row, with what is done to a view, is <see cref="ViewTabs"/>.
/// </summary>
public partial class Cards(ProjectService projectService, ItemService itemService, ViewService viewService, UserSettingsService settingsService, NavigationManager navigation) : CancellableComponent
{
    private static readonly (CardLabelDisplay Display, string Text)[] _labelDisplays =
    [
        (CardLabelDisplay.None, "Hidden"),
        (CardLabelDisplay.Below, "Names, under the title"),
        (CardLabelDisplay.Inline, "Names, beside the title"),
        (CardLabelDisplay.Dots, "Coloured dots")
    ];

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
    private int _refusedTicks;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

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

        await ReloadAsync();
    }

    // A card's add box exists only after the render that follows its button, so it is focused here.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusProjectId is not { } projectId) return;

        _focusProjectId = null;

        if (_titleInputs.TryGetValue(projectId, out var input))
        {
            await input.FocusAsync();
        }
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            projectService.Changed -= OnChanged;
            viewService.Changed -= OnChanged;
        }

        base.Dispose(isDisposing);
    }

    // A project or a view changed, here, in the row of tabs or in the sidebar: the event comes from that code, so go back through
    // the renderer. A view that was here and is gone was deleted, and the page leaves for all the cards.
    private void OnChanged() => _ = InvokeAsync(async () =>
    {
        if (_view is { } shown)
        {
            var views = await viewService.GetViewsAsync(DisposalToken);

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

        await itemService.MoveToProjectAsync(item.Id, from.Id, target.Id, DisposalToken);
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

        await itemService.CaptureAsync(title, project.Id, DisposalToken);
        _newTitles[project.Id] = "";

        await ReloadAsync();
    }

    // A ticked item stays where it is until the cards are next loaded, so a wrong tick is easy to undo.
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

    private async Task ArchiveAsync(Item item)
    {
        await itemService.SetArchivedAsync(item.Id, true, DisposalToken);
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
        await settingsService.SetCardLabelsAsync(display, DisposalToken);
        _labelDisplay = display;
    }

    private async Task ReloadAsync()
    {
        _labelDisplay = (await settingsService.GetAsync(DisposalToken)).CardLabels;
        _views = await viewService.GetViewsAsync(DisposalToken);
        _view = _views.SingleOrDefault(view => view.Id == ViewId);

        // The list a view's projects are picked from; a view that is gone shows no cards at all.
        _allProjects = _view is null ? [] : await projectService.GetProjectsAsync(DisposalToken);
        _projects = ViewId is not null && _view is null ? [] : await projectService.GetBoardAsync(ViewId, DisposalToken);

        _loadedViewId = ViewId;
        _isLoaded = true;
    }
}