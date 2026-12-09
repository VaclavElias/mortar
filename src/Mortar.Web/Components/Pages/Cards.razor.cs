using Microsoft.AspNetCore.Components.Web;
using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The projects as cards with their items: all of them, or those of one view. An item is dragged from one card
/// to another to move it, a card is dragged by its header onto another to take its place (<see cref="CardDrag"/>),
/// and a card's add button opens a box that captures straight into that project.
/// The top row, with what is done to a view, is <see cref="ViewTabs"/>, and its two menus are <see cref="CardOptions"/>;
/// <see cref="CardGrid{TCard}"/> sets the cards out in columns.
/// </summary>
public partial class Cards(ProjectService projectService, ItemService itemService, ViewService viewService, UserSettingsService settingsService, LabelDrag labelDrag, NavigationManager navigation) : CancellableComponent
{
    // The cards whose add box is open, by project id, each with what is typed in it. Several can be open at once.
    private readonly Dictionary<int, string> _newTitles = [];
    private readonly Dictionary<int, ElementReference> _titleInputs = [];
    private readonly CardDrag _drag = new();

    private List<Project>? _projects;
    private int? _focusProjectId;
    private int? _openItemId;

    private List<View> _views = [];
    private List<Project> _allProjects = [];
    private View? _view;
    private bool _isLoaded;
    private int? _loadedViewId;
    private CardLabelDisplay _labelDisplay;
    private CardLayout _cardLayout;
    private int _refusedTicks;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// The view whose projects are shown; without one, every project.
    /// </summary>
    [Parameter]
    public int? ViewId { get; set; }

    // Only what was loaded for this address says so: on the way from all the cards to a view, the view is not there yet.
    private bool IsViewMissing => _isLoaded && _loadedViewId == ViewId && ViewId is not null && _view is null;

    protected override void OnInitialized()
    {
        projectService.Changed += OnChanged;
        viewService.Changed += OnChanged;
        itemService.Captured += OnChanged;
        labelDrag.Ended += OnChanged;
    }

    // The page instance is reused when the address changes from one view to another.
    protected override async Task OnParametersSetAsync()
    {
        if (_isLoaded && _loadedViewId == ViewId) return;

        // Coming to the cards with no view named opens the view that was shown last. Once the page is here,
        // the same address is the "All" tab, and a choice like any other.
        if (!_isLoaded && ViewId is null && await GetRememberedViewIdAsync() is { } rememberedViewId)
        {
            navigation.NavigateTo($"cards/{rememberedViewId}", replace: true);
            return;
        }

        await ReloadAsync();
        await RememberViewAsync();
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
            itemService.Captured -= OnChanged;
            labelDrag.Ended -= OnChanged;
        }

        base.Dispose(isDisposing);
    }

    // A project or a view changed, here, in the row of tabs or in the sidebar, an item was added, or a label dragged from the sidebar
    // was dropped or let go: the event comes from that code, so go back through the renderer. A view that was here and is gone was deleted, and the page leaves for all the cards.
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

    // A dropped card takes the place of the card it lands on, and a dropped item moves to that card.
    private async Task DropAsync(Project target)
    {
        var (dragged, card) = (_drag.Item, _drag.Card);
        _drag.End();

        if (card is not null)
        {
            await MoveAsync(card, target);
            return;
        }

        if (dragged is not var (item, from) || from.Id == target.Id) return;

        await itemService.MoveToProjectAsync(item.Id, from.Id, target.Id, DisposalToken);
        await ReloadAsync();
    }

    // The cards load again when they hear of the move from the service. The first and the last card have no place to go to on one side.
    private Task MoveAsync(Project project, Project? target) => target is null ? Task.CompletedTask : projectService.MoveAsync(project.Id, target.Id, DisposalToken);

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

    // The box stays open after an item is added, ready for the next one. The cards load the new item when they hear of it.
    private async Task AddAsync(Project project)
    {
        if (!_newTitles.TryGetValue(project.Id, out var title) || string.IsNullOrWhiteSpace(title)) return;

        await itemService.CaptureAsync(title, project.Id, DisposalToken);
        _newTitles[project.Id] = "";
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

    // A view that was deleted since is forgotten here, by not being found.
    private async Task<int?> GetRememberedViewIdAsync()
    {
        if ((await settingsService.GetAsync(DisposalToken)).CardsViewId is not { } viewId) return null;

        var views = await viewService.GetViewsAsync(DisposalToken);

        return views.Any(view => view.Id == viewId) ? viewId : null;
    }

    // Nothing is stored for a read-only user, and looking at a view is not a change to tell them about.
    private async Task RememberViewAsync()
    {
        if (IsReadOnly || IsViewMissing) return;

        await settingsService.SetCardsViewAsync(ViewId, DisposalToken);
    }

    private async Task ReloadAsync()
    {
        var settings = await settingsService.GetAsync(DisposalToken);
        _labelDisplay = settings.CardLabels;
        _cardLayout = settings.CardLayout;

        _views = await viewService.GetViewsAsync(DisposalToken);
        _view = _views.SingleOrDefault(view => view.Id == ViewId);

        // The list a view's projects are picked from; a view that is gone shows no cards at all.
        _allProjects = _view is null ? [] : await projectService.GetProjectsAsync(DisposalToken);
        _projects = ViewId is not null && _view is null ? [] : await projectService.GetBoardAsync(ViewId, DisposalToken);

        _loadedViewId = ViewId;
        _isLoaded = true;
    }
}