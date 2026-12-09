namespace Mortar.Tests.Services;

public class MarkdownRendererTests
{
    [Fact]
    public void Markdown_BecomesHtml_WithListsTablesAndTaskLists()
    {
        var html = MarkdownRenderer.ToHtml("""
            # Roof

            Call **two** roofers, ~~three~~.

            - [x] Measure
            - [ ] Ask for quotes

            | Roofer | Quote |
            |---|---|
            | North | 1200 |
            """);

        html.Should().Contain("<h1>Roof</h1>");
        html.Should().Contain("<strong>two</strong>");
        html.Should().Contain("<del>three</del>");
        html.Should().Contain("type=\"checkbox\"");
        html.Should().Contain("<table>");
    }

    [Fact]
    public void HtmlInTheSource_IsShownAsText()
    {
        var html = MarkdownRenderer.ToHtml("Hello <script>alert(1)</script> and <img src=x onerror=alert(1)>");

        html.Should().NotContain("<script");
        html.Should().NotContain("<img");
        html.Should().Contain("&lt;script&gt;");
    }

    [Theory]
    [InlineData("[click](javascript:alert(1))")]
    [InlineData("[click](JaVaScRiPt:alert(1))")]
    [InlineData("[click](data:text/html;base64,PHNjcmlwdD4=)")]
    [InlineData("[click](vbscript:msgbox)")]
    [InlineData("[click](//elsewhere.example/page)")]
    [InlineData("![picture](javascript:alert(1))")]
    [InlineData("<javascript:alert(1)>")]
    public void ALinkThatIsNotAWebAddress_LosesItsAddress(string markdown)
    {
        var html = MarkdownRenderer.ToHtml(markdown);

        html.Should().NotContainEquivalentOf("href=\"javascript");
        html.Should().NotContainEquivalentOf("src=\"javascript");
        html.Should().NotContain("href=\"data");
        html.Should().NotContain("href=\"vbscript");
        html.Should().NotContain("href=\"//");
    }

    [Fact]
    public void AWebLink_OpensInANewTab_AndALinkOnThisSiteDoesNot()
    {
        var html = MarkdownRenderer.ToHtml("[docs](https://example.com/a) and https://example.org and [project](/projects/3) and [mail](mailto:someone@example.com)");

        html.Should().Contain("<a href=\"https://example.com/a\" target=\"_blank\" rel=\"noopener noreferrer\">docs</a>");
        html.Should().Contain("<a href=\"https://example.org\" target=\"_blank\" rel=\"noopener noreferrer\">https://example.org</a>");
        html.Should().Contain("<a href=\"/projects/3\">project</a>");
        html.Should().Contain("href=\"mailto:someone@example.com\"");
    }

    [Fact]
    public void AnEmptyBody_IsEmptyHtml()
    {
        MarkdownRenderer.ToHtml("").Should().BeEmpty();
    }

    [Theory]
    [InlineData("Before **March**, ask [the agent](https://example.com/a).\n\nThen pay.", "Before March, ask the agent.")]
    [InlineData("\r\n\r\n# Roof\r\n\r\nCall two roofers.", "Roof")]
    [InlineData("- Friday out\n- Sunday back", "Friday out")]
    [InlineData("---\n\n> Quoted `code` here", "Quoted code here")]
    [InlineData("One line\nand the next of the paragraph", "One line")]
    [InlineData("<b>bold</b> & <script>alert(1)</script>", "<b>bold</b> & <script>alert(1)</script>")]
    [InlineData("", "")]
    [InlineData("  \n\n ", "")]
    [InlineData("---\n\n***", "")]
    public void TheFirstLine_IsPlainText_WithoutTheMarksOfMarkdown(string markdown, string expected)
    {
        MarkdownRenderer.ToFirstLine(markdown).Should().Be(expected);
    }

    [Fact]
    public void ALongFirstLine_IsCut()
    {
        var line = MarkdownRenderer.ToFirstLine(string.Join(' ', Enumerable.Repeat("word", 1000)));

        line.Should().StartWith("word word").And.EndWith("word...");
        line.Length.Should().BeInRange(190, 203);
    }
}