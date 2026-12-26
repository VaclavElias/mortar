namespace Mortar.Tests.Core;

public class CapturedTextTests
{
    [Theory]
    [InlineData("Plot improvements: - Add existing dropdown - Check if something exist")]
    [InlineData("Plot improvements:- Add existing dropdown - Check if something exist")]
    [InlineData("  Plot improvements :  -  Add existing dropdown  -  - Check if something exist - ")]
    public void DashesAfterAColon_BecomeAList(string text)
    {
        var captured = CapturedText.Of(text);

        captured.Title.Should().Be("Plot improvements");
        captured.Body.Should().Be("- Add existing dropdown\n- Check if something exist");
        captured.EntryCount.Should().Be(2);
        captured.IsChecklist.Should().BeFalse();
    }

    [Theory]
    [InlineData("Trip: [] Book the ferry - two cars [x] Renew the passport")]
    [InlineData("Trip: [ ] Book the ferry - two cars [X] Renew the passport")]
    [InlineData("Trip: - [] Book the ferry - two cars - [x] Renew the passport")]
    public void BoxesAfterAColon_BecomeAChecklist_WhoseEntriesCanHoldADash(string text)
    {
        var captured = CapturedText.Of(text);

        captured.Title.Should().Be("Trip");
        captured.Body.Should().Be("- [ ] Book the ferry - two cars\n- [x] Renew the passport");
        captured.EntryCount.Should().Be(2);
        captured.IsChecklist.Should().BeTrue();
    }

    [Theory]
    [InlineData("Buy milk - semi-skimmed")]
    [InlineData("#123 Fix login")]
    [InlineData("Meeting at 10:30 - room 5")]
    [InlineData("Read https://example.com/a-b")]
    [InlineData("Shopping: milk, bread")]
    [InlineData("Shopping: -5 degrees")]
    [InlineData("Fix the array: string[] and int[]")]
    [InlineData("Shopping: -")]
    [InlineData("Shopping: [] ")]
    [InlineData(": - milk")]
    public void AnythingElse_IsATitle(string text)
    {
        var captured = CapturedText.Of(text);

        captured.Title.Should().Be(text.Trim());
        captured.Body.Should().BeEmpty();
        captured.EntryCount.Should().Be(0);
    }

    [Fact]
    public void ATitleWithAColon_KeepsIt()
    {
        CapturedText.Of("Mortar: search: - Filters").Title.Should().Be("Mortar: search");
    }

    [Fact]
    public void TheChecklist_IsShownWithBoxes()
    {
        MarkdownRenderer.ToHtml(CapturedText.Of("Trip: [] Ferry [x] Passport").Body).Should().Contain("type=\"checkbox\"").And.NotContain("[x]");
    }

    // What an add box shows under it before Enter: the notes as they will read, an entry to a line.
    [Fact]
    public void TheList_IsShownAnEntryToALine()
    {
        var html = MarkdownRenderer.ToHtml(CapturedText.Of("Plot: - Add a dropdown - Check the names").Body);

        html.Should().Contain("<li>Add a dropdown</li>").And.Contain("<li>Check the names</li>");
    }

    [Fact]
    public void TheChecklist_IsShownABoxToAnEntry_TickedWhereItWasTyped()
    {
        var html = MarkdownRenderer.ToHtml(CapturedText.Of("Trip: [] Ferry [x] Passport").Body);

        html.Should().Contain("type=\"checkbox\"", Exactly.Twice()).And.Contain("checked=\"checked\"", Exactly.Once());
    }
}