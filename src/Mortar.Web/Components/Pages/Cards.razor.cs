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
/// columns shown (<see cref="Arrangement"/>). The page reads the board again after every change, one made here or
/// one <see cref="ChangeNotifier"/> says, and the new board follows the one that is shown
/// (<see cref="Board.Following"/>), so an item keeps its place on its card. When the user asks for what is stored
/// now, with <see cref="RefreshButton"/>, the board is shown as it was read, as a fresh visit shows it.
/// </summary>
public partial class Cards(BoardQueries boardQueries, ProjectService projectService, ViewService viewService, UserSettingsService settingsService, ChangeNotifier changes, LabelDrag labelDrag, NavigationManager navigation) : CancellableComponent
{
    private readonly CardDrag _drag = new();
    private readonly CardAddBoxes _addBoxes = new();
    private readonly LatestRequest _loads = new();

    // The items that came from elsewhere while the user was typing or dragging here: they wait to be asked for.
    private readonly HashSet<int> _heldIds = [];

    private Board? _board;
    private int? _openItemId;

    private List<View> _views = [];
    private List<ProjectSummary> _allProjects = [];
    private View? _view;
    private bool _isLoaded;
    private int? _loadedViewId;

    // The user asked for what is stored now: the next board is shown as it was read, and follows no order.
    private bool _isShownAfresh;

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

    // While something is typed in an add box or anything is dragged, an item that came in would move what is
    // under the user's hand.
    private bool IsBusy => _drag.IsDragging || labelDrag.IsDragging || _addBoxes.HasText;

    protected override void OnInitialized()
    {
        changes.Changed += OnDataChanged;
        labelDrag.Ended += OnLabelDragEnded;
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

        await RefreshAsync();
        await RememberViewAsync();
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            changes.Changed -= OnDataChanged;
            labelDrag.Ended -= OnLabelDragEnded;
        }

        base.Dispose(isDisposing);
    }

    // Every kind of change shows on the cards: a project or a view, here, in the row of tabs or in the sidebar, a
    // card put in another place, a label, an item added or changed, wherever that was done. The event comes from
    // other code, so go back through the renderer. What comes from elsewhere while the user is typing or dragging
    // here is held back, until the user asks for what is stored now: then all of it comes in.
    private void OnDataChanged(ChangeNotice notice) => _ = InvokeAsync(async () =>
    {
        if (notice.Kind is DataChange.Anything)
        {
            _heldIds.Clear();
            _isShownAfresh = true;
        }
        else if (notice.IsFromElsewhere && IsBusy)
        {
            _heldIds.UnionWith(notice.ItemIds);
        }

        await RefreshAsync();
        StateHasChanged();
    });

    // A label dragged from the sidebar was dropped or let go: the item it was over is drawn plain again.
    private void OnLabelDragEnded() => _ = InvokeAsync(async () =>
    {
        await RefreshAsync();
        StateHasChanged();
    });

    // The board takes the answer in by the item's id, and the page then draws every card again: the item is done,
    // or not, on each card that shows it, and stays where it is for as long as the cards are shown, so a wrong
    // tick is easy to undo.
    private void ApplyTick(ItemDoneResult result) => _board?.Apply(result);

    private async Task CloseItemAsync()
    {
        _openItemId = null;

        await RefreshAsync();
    }

    // What was held back comes in, where a fresh page would have it.
    private Task ShowWaitingAsync()
    {
        _heldIds.Clear();

        return RefreshAsync();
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

    // Reads again what the page shows and takes it in place. A change is often asked about twice at once, by its
    // notice and by the card that made it, which is one load; and of two loads that overlap, the later one's
    // answer is the one taken in.
    private async Task RefreshAsync()
    {
        if (await _loads.BeginAsync() is not { } request) return;

        var viewId = ViewId;
        var settings = await settingsService.GetAsync(DisposalToken);
        var views = await viewService.GetViewsAsync(DisposalToken);
        var view = views.SingleOrDefault(view => view.Id == viewId);

        // The list a view's projects are picked from; a view that is gone shows no cards at all.
        List<ProjectSummary> allProjects = view is null ? [] : await projectService.GetProjectsAsync(DisposalToken);
        var board = viewId is not null && view is null ? new Board([], []) : await boardQueries.GetAsync(viewId, DisposalToken);

        if (!_loads.IsLatest(request)) return;

        var isSameView = _isLoaded && _loadedViewId == viewId;

        // A view that was here and is gone was deleted, and the page leaves for all the cards.
        if (isSameView && _view is not null && view is null)
        {
            navigation.NavigateTo("cards");
            return;
        }

        _labelDisplay = settings.CardLabels;
        _cardLayout = settings.CardLayoutOf(view?.Id);
        _views = views;
        _view = view;
        _allProjects = allProjects;

        // The same view read again follows what is shown, so every item keeps its place; another view, and the
        // same one when the user asked for what is stored now, is shown as it was read.
        _board = isSameView && !_isShownAfresh && _board is { } shown ? board.Following(shown, _heldIds) : board;
        _loadedViewId = viewId;
        _isLoaded = true;
        _isShownAfresh = false;
    }
}