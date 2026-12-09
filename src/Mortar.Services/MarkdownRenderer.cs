using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Mortar.Services;

/// <summary>
/// Turns an item's Markdown into HTML that is safe to put on a page: HTML written in the source is shown as text,
/// and a link goes only to a web address, an email address or a place on this site.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UseAutoLinks()
        .UsePipeTables()
        .UseTaskLists()
        .UseEmphasisExtras()
        .Build();

    private static readonly string[] _safeSchemes = [Uri.UriSchemeHttp, Uri.UriSchemeHttps, Uri.UriSchemeMailto];

    // A first line is found near the start, so a long text is not read to its end; a hint is cut where a row has no more room anyway.
    private const int FirstLineSourceLength = 2000;
    private const int FirstLineMaxLength = 200;

    public static string ToHtml(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var document = Markdown.Parse(markdown, _pipeline);

        // Markdown allows a link of any scheme, `javascript:` included, so every address is checked.
        foreach (var link in document.Descendants<LinkInline>().ToList())
        {
            if (!IsSafe(link.Url))
            {
                link.Url = "";
            }
            else if (!link.IsImage && IsAbsolute(link.Url))
            {
                OpenInNewTab(link);
            }
        }

        foreach (var link in document.Descendants<AutolinkInline>().ToList())
        {
            if (IsSafe(link.IsEmail ? $"mailto:{link.Url}" : link.Url))
            {
                OpenInNewTab(link);
            }
            else
            {
                link.ReplaceBy(new LiteralInline(link.Url));
            }
        }

        return document.ToHtml(_pipeline);
    }

    /// <summary>
    /// Returns the first line of the Markdown that says something, as plain text with the marks of Markdown taken off,
    /// for a hint of what an item's notes hold. It is text and not HTML: a page writes it as it writes a title.
    /// Notes with nothing to read give an empty string.
    /// </summary>
    public static string ToFirstLine(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        if (string.IsNullOrWhiteSpace(markdown)) return "";

        var source = markdown.Length > FirstLineSourceLength ? markdown[..FirstLineSourceLength] : markdown;

        var line = Markdown.ToPlainText(source, _pipeline)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(text => text.Any(char.IsLetterOrDigit)) ?? "";

        return line.Length > FirstLineMaxLength ? $"{line[..FirstLineMaxLength].TrimEnd()}..." : line;
    }

    // An address with no scheme stays on this site. A browser ignores white space inside a scheme, so a colon
    // before the first slash counts as a scheme whatever stands in front of it.
    private static bool IsSafe(string? url)
    {
        if (string.IsNullOrEmpty(url)) return true;

        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute) && !url.StartsWith('/')) return _safeSchemes.Contains(absolute.Scheme);
        if (url.StartsWith("//", StringComparison.Ordinal)) return false;

        var firstSegment = url.AsSpan(0, url.AsSpan().IndexOfAny('/', '?', '#') is var end and >= 0 ? end : url.Length);

        return !firstSegment.Contains(':');
    }

    private static bool IsAbsolute(string? url) => url?.Contains(':') == true;

    // A link out of Mortar opens beside it and learns nothing about the page it came from.
    private static void OpenInNewTab(MarkdownObject link)
    {
        var attributes = link.GetAttributes();
        attributes.AddPropertyIfNotExist("target", "_blank");
        attributes.AddPropertyIfNotExist("rel", "noopener noreferrer");
    }
}