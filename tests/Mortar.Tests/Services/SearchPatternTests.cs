namespace Mortar.Tests.Services;

public class SearchPatternTests
{
    [Fact]
    public void EveryWord_BecomesAPattern_WhateverTheSpaceBetweenThem()
    {
        SearchPattern.Of("  boiler \t plumb\n").Should().Equal("%boiler%", "%plumb%");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ATextWithNoWord_HasNoPattern(string? text)
    {
        SearchPattern.Of(text).Should().BeEmpty();
    }

    [Fact]
    public void AWildcard_IsEscaped_SoItIsLookedForAsWritten()
    {
        SearchPattern.Of(@"50% r_i [draft] a\b").Should().Equal(@"%50\%%", @"%r\_i%", @"%\[draft]%", @"%a\\b%");
    }

    [Fact]
    public void AWordThatComesTwice_IsLookedForOnce_WhateverItsCapitals()
    {
        SearchPattern.Of("Roof roof ROOF tiles").Should().Equal("%Roof%", "%tiles%");
    }

    [Fact]
    public void TheWordsBeyondTheLimit_AreLeftOut()
    {
        var words = Enumerable.Range(1, SearchPattern.MaxWords + 3).Select(number => $"word{number}");

        var patterns = SearchPattern.Of(string.Join(' ', words));

        patterns.Should().HaveCount(SearchPattern.MaxWords);
        patterns[^1].Should().Be($"%word{SearchPattern.MaxWords}%");
    }
}