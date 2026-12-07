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
    internal const int TextMaxLength = 200;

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

        var address = navigation.ToAbsoluteUri(navigation.Uri);

        return navigation.ToBaseRelativePath(address.GetLeftPart(UriPartial.Path)).Equals(Path, StringComparison.OrdinalIgnoreCase);
    }
}