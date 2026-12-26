using System.Globalization;
using Microsoft.AspNetCore.Components.Routing;
using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Layout;

/// <summary>
/// The search box of the top bar, which goes to the search page on Enter. On a label's, a project's, the starred
/// and the archive page it holds the filter that stands for the page, ready to be narrowed.
/// </summary>
public partial class SearchBox(ProjectService projectService, ChangeNotifier changes, NavigationManager navigation) : CancellableComponent
{
    private string _text = "";
    private string _pageText = "";
    private string? _pageBeforeSearch;

    protected override async Task OnInitializedAsync()
    {
        navigation.LocationChanged += OnLocationChanged;
        changes.Changed += OnChanged;

        await ShowPageAsync();
    }

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            navigation.LocationChanged -= OnLocationChanged;
            changes.Changed -= OnChanged;
        }

        base.Dispose(isDisposing);
    }

    private void Search()
    {
        if (string.IsNullOrWhiteSpace(_text)) return;

        navigation.NavigateTo(SearchAddress.Of(_text));
    }

    // An emptied box ends the search: back to the page it started from, or to the inbox when the search page
    // was the first one opened. On another page there is nothing to leave, and the next search looks everywhere.
    private void Clear()
    {
        _text = "";

        if (!SearchAddress.IsShownBy(navigation)) return;

        navigation.NavigateTo(_pageBeforeSearch ?? "inbox");
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs args) => Follow();

    // A project can be renamed while its page is shown. What was typed in the meantime stays.
    private void OnChanged(ChangeNotice notice)
    {
        if (notice.Kind is DataChange.Projects && _text == _pageText) Follow();
    }

    private void Follow() => _ = InvokeAsync(async () =>
    {
        await ShowPageAsync();
        StateHasChanged();
    });

    // The page is remembered as the one to go back to when a search ends; a second search does not replace it.
    private async Task ShowPageAsync()
    {
        var address = navigation.Uri;

        if (!SearchAddress.IsShownBy(navigation)) _pageBeforeSearch = address;

        var text = await TextOfPageAsync();

        // Another page was opened while the project's name was looked up, and that one says what the box holds.
        if (address != navigation.Uri) return;

        _pageText = text;
        _text = text;
    }

    private async Task<string> TextOfPageAsync()
    {
        if (SearchAddress.IsShownBy(navigation)) return SearchAddress.TextOf(navigation);

        var filter = SearchAddress.PathOf(navigation).Split('/', 2) switch
        {
            ["starred"] => SearchQuery.Starred,
            ["archive"] => SearchQuery.Archive,
            ["labels", { Length: > 0 } name] => SearchQuery.ForLabel(Uri.UnescapeDataString(name)),
            ["projects", var id] when int.TryParse(id, CultureInfo.InvariantCulture, out var projectId) => await FilterOfProjectAsync(projectId),
            _ => null
        };

        // The space is there so that the next word can be typed straight away.
        return filter is null ? "" : $"{filter} ";
    }

    private async Task<string?> FilterOfProjectAsync(int projectId) =>
        await projectService.GetAsync(projectId, DisposalToken) is { } project ? SearchQuery.ForProject(project.Name) : null;
}