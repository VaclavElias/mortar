using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The projects as cards with their items: all of them, or those of one view. A card is <see cref="ProjectCard"/>;
/// what crosses cards is here: an item dragged from one card to another moves, and a card dragged by its header
/// onto another takes its place (<see cref="CardDrag"/>).
/// The top row, with what is done to a view, is <see cref="ViewTabs"/>, and its two menus are <see cref="CardOptions"/>;
/// <see cref="CardGrid{TCard}"/> sets the cards out in columns.
/// </summary>
public partial class Cards(ProjectService projectService, ItemService itemService, ViewService viewService, UserSettingsService settingsService, ChangeNotifier changes, LabelDrag labelDrag, NavigationManager navigation) : CancellableComponent
{
    private readonly CardDrag _drag = new();

    private List<Project>? _projects;
    private int? _openItemId;

    private List<View> _views = [];
    private List<Project> _allProjects = [];
    private View? _view;
    private bool _isLoaded;
    private int? _loadedViewId;
    private CardLabelDisplay _labelDisplay;
    private CardLayout _cardLayout;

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
        changes.Changed += OnDataChanged;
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

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            changes.Changed -= OnDataChanged;
            labelDrag.Ended -= OnChanged;
        }

        base.Dispose(isDisposing);
    }

    // A project or a view changed, here, in the row of tabs or in the sidebar, an item was added, or one was changed in
    // a dialog of the shell's. Any other change to an item that exists is drawn by the card that made it, and a label
    // has no change the cards show.
    private void OnDataChanged(DataChange change)
    {
        if (change is DataChange.Projects or DataChange.Views or DataChange.ItemCaptured or DataChange.ItemsElsewhere) OnChanged();
    }

    // Also when a label dragged from the sidebar was dropped or let go. The event comes from other code, so go back
    // through the renderer. A view that was here and is gone was deleted, and the page leaves for all the cards.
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

    // A dropped card takes the place of the card it lands on, and the cards load again when they hear of the move
    // from the service. A dropped item moves to that card.
    private async Task DropAsync(Project target)
    {
        var (dragged, card) = (_drag.Item, _drag.Card);
        _drag.End();

        if (card is not null)
        {
            await projectService.MoveAsync(card.Id, target.Id);
            return;
        }

        if (dragged is not var (item, from) || from.Id == target.Id) return;

        await itemService.MoveToProjectAsync(item.Id, from.Id, target.Id);
        await ReloadAsync();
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

        await settingsService.SetCardsViewAsync(ViewId);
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