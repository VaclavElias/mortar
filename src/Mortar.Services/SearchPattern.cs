namespace Mortar.Services;

/// <summary>
/// Turns the text of a search into the patterns of SQL's <c>LIKE</c>, one for each word.
/// </summary>
internal static class SearchPattern
{
    /// <summary>
    /// The words beyond these are left out, so a long text does not become a long query.
    /// </summary>
    internal const int MaxWords = 8;

    /// <summary>
    /// The escape character of the patterns, which a query hands to <c>LIKE</c> with each of them.
    /// </summary>
    internal const string Escape = "\\";

    /// <summary>
    /// Returns a pattern for each different word of the text, none for a text with no word. A word is looked for
    /// as it is written: what <c>LIKE</c> reads as a wildcard is escaped.
    /// </summary>
    internal static List<string> Of(string? text) =>
        (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxWords)
            .Select(word => $"%{EscapeWildcards(word)}%")
            .ToList();

    private static string EscapeWildcards(string word) =>
        word.Replace(Escape, Escape + Escape)
            .Replace("%", Escape + "%")
            .Replace("_", Escape + "_")
            .Replace("[", Escape + "[");
}