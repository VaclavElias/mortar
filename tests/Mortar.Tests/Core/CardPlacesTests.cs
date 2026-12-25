namespace Mortar.Tests.Core;

/// <summary>
/// Where the cards of a view go for a number of columns, from the cards shown and what is stored of the user's
/// arrangements: the arrangement of that number, or else the cards dealt in the order of the arrangement changed
/// last. No database is needed.
/// </summary>
public class CardPlacesTests
{
    private const int HomeView = 5;
    private const int QuietView = 6;

    private static readonly DateTime _day = new(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void WithNothingStored_TheCardsAreDealtInTheOrderTheyCameToTheUser()
    {
        var places = new CardPlaces(null, [1, 2, 3, 4, 5], []);

        places.Cards.Should().Equal(1, 2, 3, 4, 5);
        places.HasArrangements.Should().BeFalse();
        places.IsArranged(3).Should().BeFalse();
        Shown(places.For(3)).Should().Be("1,4 | 2,5 | 3");
        Shown(places.For(1)).Should().Be("1,2,3,4,5");
    }

    [Fact]
    public void TheDefaultOrder_SaysHowTheCardsAreDealt_PastAProjectThatIsGone_WithACardItDoesNotHoldLast()
    {
        var places = new CardPlaces(null, [1, 2, 3, 4, 5], [Stored(1, null, null, "[[1,3,9,2]]")]);

        places.Cards.Should().Equal(1, 3, 2, 4, 5);
        places.HasArrangements.Should().BeFalse("the default order is no arrangement of a number of columns");
        Shown(places.For(2)).Should().Be("1,2,5 | 3,4");
    }

    [Fact]
    public void TheArrangementOfTheNumberOfColumnsShown_IsSetOutAsItIsStored_AnEmptyColumnIncluded()
    {
        var places = new CardPlaces(null, [1, 2, 3, 4], [Stored(1, null, null, "[[1,2,3,4]]"), Stored(2, null, 4, "[[1,4],[3],[],[2]]", minutes: 1)]);

        places.HasArrangements.Should().BeTrue();
        places.IsArranged(4).Should().BeTrue();
        places.IsArranged(3).Should().BeFalse();
        Shown(places.For(4)).Should().Be("1,4 | 3 |  | 2");
    }

    [Fact]
    public void AnotherNumberOfColumns_IsDealtFromTheArrangementChangedLast_ReadAcross()
    {
        var places = new CardPlaces(null, [1, 2, 3, 4], [
            Stored(1, null, null, "[[1,2,3,4]]"),
            Stored(2, null, 4, "[[4],[3],[2],[1]]", minutes: 1),
            Stored(3, null, 3, "[[1,4],[3],[2]]", minutes: 2)
        ]);

        places.Cards.Should().Equal(1, 3, 2, 4);
        Shown(places.For(2)).Should().Be("1,2 | 3,4");
        Shown(places.For(4)).Should().Be("4 | 3 | 2 | 1", "the number of columns that has an arrangement keeps its own");
    }

    [Fact]
    public void OfTwoArrangementsChangedAtTheSameTime_TheOneMadeLaterCountsAsLast()
    {
        var places = new CardPlaces(null, [1, 2, 3], [Stored(7, null, 2, "[[3,2],[1]]"), Stored(4, null, 3, "[[1],[2],[3]]")]);

        places.Cards.Should().Equal(3, 1, 2);
    }

    [Fact]
    public void AViewWithNoArrangement_StartsFromTheOneChangedLastInAllTheCards_WithoutTheCardsItDoesNotShow()
    {
        var places = new CardPlaces(HomeView, [1, 3, 4], [Stored(1, null, null, "[[1,2,3,4]]"), Stored(2, null, 2, "[[1,2],[4,3]]", minutes: 1)]);

        places.Cards.Should().Equal(1, 4, 3);
        places.HasArrangements.Should().BeFalse("an arrangement of all the cards is not the view's");
        places.IsArranged(2).Should().BeFalse();
        Shown(places.For(2)).Should().Be("1,3 | 4");
    }

    [Fact]
    public void AViewWithNoArrangementAnywhere_StartsFromTheDefaultOrder()
    {
        var places = new CardPlaces(HomeView, [1, 3, 4], [Stored(1, null, null, "[[1,4,2,3]]")]);

        places.Cards.Should().Equal(1, 4, 3);
    }

    [Fact]
    public void AViewsOwnArrangement_CountsBeforeALaterOneOfAllTheCards_AndAnotherViewsNotAtAll()
    {
        CardArrangement[] stored =
        [
            Stored(1, null, null, "[[1,2,3,4]]"),
            Stored(2, HomeView, 3, "[[4],[1],[3]]", minutes: 1),
            Stored(3, null, 2, "[[3,1],[4,2]]", minutes: 2),
            Stored(4, QuietView, 2, "[[1],[4,3]]", minutes: 3)
        ];

        var home = new CardPlaces(HomeView, [1, 3, 4], stored);
        var all = new CardPlaces(null, [1, 2, 3, 4], stored);

        home.Cards.Should().Equal(4, 1, 3);
        home.IsArranged(3).Should().BeTrue();
        home.IsArranged(2).Should().BeFalse();
        Shown(home.For(2)).Should().Be("4,3 | 1");

        all.Cards.Should().Equal(3, 4, 1, 2);
        all.IsArranged(2).Should().BeTrue();
        all.IsArranged(3).Should().BeFalse();
    }

    [Fact]
    public void ACardAnArrangementDoesNotHold_GoesToTheBottomOfTheColumnWithTheFewestCards_TheLeftmostOfEquals()
    {
        var places = new CardPlaces(null, [1, 2, 3, 4, 5, 6], [Stored(1, null, 3, "[[1,2],[3],[]]")]);

        // 4 goes to the empty column, 5 to the first of the two with one card, and 6 to the other.
        Shown(places.For(3)).Should().Be("1,2 | 3,5 | 4,6");
    }

    [Fact]
    public void AStoredId_ThatIsGone_IsPassedOver_AndOneThatComesTwiceCountsOnce()
    {
        var places = new CardPlaces(null, [1, 2, 3], [Stored(1, null, 3, "[[1,9,2],[2,3,1],[8]]")]);

        Shown(places.For(3)).Should().Be("1,2 | 3 | ");
    }

    [Fact]
    public void AnArrangementWithFewerColumnsThanItsNumber_GetsEmptyOnes_AndTheCardsOfOneTooManyArePlacedAnew()
    {
        var fewer = new CardPlaces(null, [1, 2, 3], [Stored(1, null, 3, "[[1,2,3]]")]);
        var more = new CardPlaces(null, [1, 2, 3, 4, 5], [Stored(1, null, 2, "[[1,2],[3],[4,5]]")]);

        Shown(fewer.For(3)).Should().Be("1,2,3 |  | ");
        Shown(more.For(2)).Should().Be("1,2,5 | 3,4");
    }

    [Theory]
    [InlineData("")]
    [InlineData("oops")]
    [InlineData("[1,2,3]")]
    [InlineData("[[1,2],null]")]
    public void AnArrangementWhoseTextCannotBeRead_CountsAsNone(string text)
    {
        var places = new CardPlaces(null, [1, 2, 3], [Stored(1, null, null, "[[3,2,1]]"), Stored(2, null, 2, text, minutes: 1)]);

        places.HasArrangements.Should().BeFalse();
        places.IsArranged(2).Should().BeFalse();
        places.Cards.Should().Equal(3, 2, 1);
        Shown(places.For(2)).Should().Be("3,1 | 2");
    }

    [Fact]
    public void ACardThatIsShownTwice_HasOnePlace_AndNoColumnsAtAll_IsRefused()
    {
        var places = new CardPlaces(null, [1, 2, 2, 1, 3], []);
        var act = () => places.For(0);

        places.Cards.Should().Equal(1, 2, 3);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static CardArrangement Stored(int id, int? viewId, int? columnCount, string columns, int minutes = 0) =>
        new() { Id = id, UserId = 1, ViewId = viewId, ColumnCount = columnCount, Columns = columns, ChangedAt = _day.AddMinutes(minutes) };

    // The columns as one line, "1,2 | 3": a failure then shows where every card is.
    private static string Shown(List<List<int>> columns) => string.Join(" | ", columns.Select(column => string.Join(',', column)));
}