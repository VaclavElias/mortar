using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The projects as cards with their items: all of them, or those of one view. A card is <see cref="ProjectCard"/>;
/// what crosses cards is held here and handed to every card: the <see cref="Board"/>, which holds each item once,
/// so a tick on one card shows on every card that has the item; what is dragged, an item to another card or a card
/// by its header to another place (<see cref="CardDrag"/>), which whatever it is dropped on moves; and what is typed
/// in the add boxes (<see cref="CardAddBoxes"/>).
/// The top row, with what is done to a view, is <see cref="ViewTabs"/>, and its two menus are <see cref="CardOptions"/>;
/// <see cref="CardGrid"/> sets the cards out in columns, where the user put them for the view and the number of
/// columns shown (<see cref="Arrangement"/>).
/// </summary>
public partial class Cards(BoardQueries boardQueries, ProjectService projectService, ViewService viewService, UserSettingsService settingsService, ChangeNotifier changes, LabelDrag labelDrag, NavigationManager navigation) : CancellableComponent
{
    private readonly CardDrag _drag = new();
    private readonly CardAddBoxes _addBoxes = new();

    private Board? _board;
    private int? _openItemId;

    private List<View> _views = [];
    private List<ProjectSummary> _allProjects = [];
    private View? _view;
    private bool _isLoaded;
    private int? _loadedViewId;
    private CardLabelDisplay _labelDisplay;
    private CardLayout _cardLayout;

    // How wide the window is, once the browser has said so.
    private ScreenBreakpoint? _breakpoint;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// The view whose projects are shown; without one, every project.
    /// </summary>
    [Parameter]
    public int? ViewId { get; set; }

    // Only what was loaded for this address says so: on the way from all the cards to a view, the view is not there yet.
    private bool IsViewMissing => _isLoaded && _loadedViewId == ViewId && ViewId is not null && _view is null;

    // The arrangement that is shown: that of the view the board was loaded for, in as many columns as the layout
    // gives the window's width. There is none until the width is known.
    private ArrangementKey? Arrangement => _breakpoint is { } reached ? new(_loadedViewId, CardColumns.CountOf(_cardLayout, reached)) : null;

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

    // A project or a view changed, here, in the row of tabs or in the sidebar, a card was put in another place, an
    // item was added, or one was changed in a dialog of the shell's. Any other change to an item that exists is drawn
    // here by whoever made it, a tick from its answer, and a label has no change the cards show.
    private void OnDataChanged(DataChange change)
    {
        if (change is DataChange.Projects or DataChange.Views or DataChange.CardsArranged or DataChange.ItemCaptured or DataChange.ItemsElsewhere) OnChanged();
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

    // The board takes the answer in by the item's id, and the page then draws every card again: the item is done,
    // or not, on each card that shows it, and stays where it is until the cards are next loaded, so a wrong tick
    // is easy to undo.
    private void ApplyTick(ItemDoneResult result) => _board?.Apply(result);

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
        _board = ViewId is not null && _view is null ? new Board([], []) : await boardQueries.GetAsync(ViewId, DisposalToken);

        _loadedViewId = ViewId;
        _isLoaded = true;
    }
}