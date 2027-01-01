namespace Mortar.Tests.Core;

public class SearchQueryTests
{
    [Fact]
    public void AName_IsWrittenInSmallLetters_WithADashForASpace()
    {
        SearchQuery.ForLabel("Learning").Should().Be("label:learning");
        SearchQuery.ForProject("Plot improvements 2027").Should().Be("project:plot-improvements-2027");
    }

    [Fact]
    public void Filters_AreTakenOutOfTheWords_WhateverTheirCapitalsAndOrder()
    {
        var query = SearchQuery.Of("boiler Label:to-do PROJECT:the-cabin plumb is:starred");

        query.Patterns.Should().Equal("%boiler%", "%plumb%");
        query.Labels.Should().Equal("to-do");
        query.Projects.Should().Equal("the-cabin");
        query.IsStarred.Should().BeTrue();
        query.IsInArchive.Should().BeFalse();
    }

    [Theory]
    [InlineData("in:starred", true, false, false)]
    [InlineData("is:starred", true, false, false)]
    [InlineData("in:inbox", false, true, false)]
    [InlineData("is:archived", false, false, true)]
    [InlineData("in:archive", false, false, true)]
    public void InAndIs_AreTakenForEachOther(string text, bool isStarred, bool isInInbox, bool isInArchive)
    {
        var query = SearchQuery.Of(text);

        query.IsStarred.Should().Be(isStarred);
        query.IsInInbox.Should().Be(isInInbox);
        query.IsInArchive.Should().Be(isInArchive);
        query.Patterns.Should().BeEmpty();
        query.IsEmpty.Should().BeFalse();
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("label:")]
    [InlineData(":learning")]
    [InlineData("is:late")]
    public void WhatOnlyLooksLikeAFilter_IsAWord(string text)
    {
        var query = SearchQuery.Of(text);

        query.Patterns.Should().Equal($"%{text}%");
        query.IsOfPage.Should().BeFalse();
    }

    [Fact]
    public void ANameWithAColon_IsReadBackWhole()
    {
        SearchQuery.Of(SearchQuery.ForLabel("Area: garden")).Labels.Should().Equal("area:-garden");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void ATextWithNothingInIt_AsksForNothing(string? text)
    {
        SearchQuery.Of(text).IsEmpty.Should().BeTrue();
    }

    [Theory]
    [InlineData("door", true)]
    [InlineData("paint DOOR", true)]
    [InlineData("paint", false)]
    [InlineData("label:door", false)]
    [InlineData(null, false)]
    public void AWordInASubtask_IsFound_AndAFilterIsNoWord(string? text, bool isFound)
    {
        var item = new ItemSummary { Id = 1, OwnerId = 1, Title = "Paint the shed", Subtasks = [new Subtask(2, "Sand the door", false)] };

        SearchQuery.FindsSubtaskOf(text, item).Should().Be(isFound);
    }
}