using Microsoft.AspNetCore.WebUtilities;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// The address of the search page, which carries the text looked for: the top bar's box writes it
/// and reads it back, so the box shows what the page shows.
/// </summary>
internal static class SearchAddress
{
    internal const string Path = "search";
    internal const string TextName = "q";

    // Room for a filter with a project's name, which can be 200 characters, and for words after it.
    internal const int TextMaxLength = 300;

    /// <summary>
    /// The address, relative to the site, that searches for a text.
    /// </summary>
    internal static string Of(string text) => $"{Path}?{TextName}={Uri.EscapeDataString(text.Trim())}";

    /// <summary>
    /// The text an address searches for, or nothing when it is not the search page's.
    /// </summary>
    internal static string TextOf(NavigationManager navigation)
    {
        if (!IsShownBy(navigation)) return "";

        var address = navigation.ToAbsoluteUri(navigation.Uri);

        return QueryHelpers.ParseQuery(address.Query).TryGetValue(TextName, out var text) ? text.ToString() : "";
    }

    /// <summary>
    /// Whether the page the browser shows is the search page.
    /// </summary>
    internal static bool IsShownBy(NavigationManager navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        return PathOf(navigation).Equals(Path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The path of the page the browser shows, relative to the site and as it is written in the address.
    /// </summary>
    internal static string PathOf(NavigationManager navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        return navigation.ToBaseRelativePath(navigation.ToAbsoluteUri(navigation.Uri).GetLeftPart(UriPartial.Path));
    }
}