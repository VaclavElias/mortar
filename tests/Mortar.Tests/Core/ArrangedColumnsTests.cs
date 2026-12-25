namespace Mortar.Tests.Core;

/// <summary>
/// The columns of an arrangement: the text they are stored as, how they read across and how cards are dealt.
/// No database is needed.
/// </summary>
public class ArrangedColumnsTests
{
    [Fact]
    public void Columns_AreWrittenAsListsOfIds_AndReadBackAsTheyWere()
    {
        List<List<int>> columns = [[1, 7], [3], [], [9]];

        var text = ArrangedColumns.Write(columns);

        text.Should().Be("[[1,7],[3],[],[9]]");
        ArrangedColumns.Read(text).Should().BeEquivalentTo(columns, options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    [InlineData("not json")]
    [InlineData("[1,2,3]")]
    [InlineData("[[1,2],null]")]
    [InlineData("[[1,\"two\"]]")]
    [InlineData("{\"columns\":[[1]]}")]
    [InlineData("[[1,2]")]
    public void TextThatIsNoColumns_ReadsAsNoArrangement(string? text)
    {
        ArrangedColumns.Read(text).Should().BeNull();
    }

    [Fact]
    public void Columns_ReadAcross_TheFirstOfEveryColumnThenTheSecond_PastAColumnThatIsShorter()
    {
        ArrangedColumns.ReadAcross(Columns([1, 7, 8], [3], [], [9, 2])).Should().Equal(1, 3, 9, 7, 2, 8);
        ArrangedColumns.ReadAcross(Columns()).Should().BeEmpty();
        ArrangedColumns.ReadAcross(Columns([], [])).Should().BeEmpty();
    }

    [Fact]
    public void Cards_AreDealtLeftToRight_AndThenAgainFromTheLeft_WithEveryColumnThereEvenWhenEmpty()
    {
        ArrangedColumns.Deal([1, 2, 3, 4, 5], 3).Should().BeEquivalentTo(Columns([1, 4], [2, 5], [3]), options => options.WithStrictOrdering());
        ArrangedColumns.Deal([1, 2], 4).Should().BeEquivalentTo(Columns([1], [2], [], []), options => options.WithStrictOrdering());
        ArrangedColumns.Deal([1, 2, 3], 1).Should().BeEquivalentTo(Columns([1, 2, 3]), options => options.WithStrictOrdering());
        ArrangedColumns.Deal([], 2).Should().BeEquivalentTo(Columns([], []), options => options.WithStrictOrdering());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(9)]
    public void CardsThatWereDealt_ReadAcrossInTheOrderTheyWereDealtIn(int columnCount)
    {
        int[] cards = [4, 8, 15, 16, 23, 42, 7];

        ArrangedColumns.ReadAcross(ArrangedColumns.Deal(cards, columnCount)).Should().Equal(cards);
    }

    [Fact]
    public void DealingIntoNoColumns_IsRefused()
    {
        var act = () => ArrangedColumns.Deal([1, 2], 0);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static List<List<int>> Columns(params List<int>[] columns) => [.. columns];
}