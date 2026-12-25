namespace Mortar.Tests.Core;

/// <summary>
/// The moves of a card within an arrangement: onto another card, to the end of a column, and one step up, down,
/// left or right. No database is needed.
/// </summary>
public class CardMovesTests
{
    [Fact]
    public void ACardPutOntoOneOfAnotherColumn_TakesItsPlace_AndThatCardAndThoseBelowMoveDown()
    {
        var columns = Columns([1, 2, 3], [4, 5, 6]);

        CardMoves.Onto(columns, 1, 5).Should().BeTrue();

        Shown(columns).Should().Be("2,3 | 4,1,5,6");
    }

    [Fact]
    public void ACardPutOntoOneOfItsOwnColumn_TakesItsPlace_AndTheCardsBetweenMoveTowardsWhereItCameFrom()
    {
        var down = Columns([1, 2, 3, 4]);
        var up = Columns([1, 2, 3, 4]);

        CardMoves.Onto(down, 1, 3).Should().BeTrue();
        CardMoves.Onto(up, 4, 2).Should().BeTrue();

        Shown(down).Should().Be("2,3,1,4");
        Shown(up).Should().Be("1,4,2,3");
    }

    [Fact]
    public void ACardPutOntoItself_OrOntoACardThatIsNotThere_OrACardThatIsNotThere_ChangesNothing()
    {
        var columns = Columns([1, 2], [3]);

        CardMoves.Onto(columns, 1, 1).Should().BeFalse();
        CardMoves.Onto(columns, 1, 9).Should().BeFalse();
        CardMoves.Onto(columns, 9, 1).Should().BeFalse();

        Shown(columns).Should().Be("1,2 | 3");
    }

    [Fact]
    public void ACard_GoesToTheEndOfAColumn_AnEmptyOneAndItsOwnIncluded()
    {
        var columns = Columns([1, 2], [], [3]);

        CardMoves.ToEndOf(columns, 1, 1).Should().BeTrue();
        Shown(columns).Should().Be("2 | 1 | 3");

        CardMoves.ToEndOf(columns, 2, 2).Should().BeTrue();
        Shown(columns).Should().Be(" | 1 | 3,2");

        CardMoves.ToEndOf(columns, 3, 2).Should().BeTrue();
        Shown(columns).Should().Be(" | 1 | 2,3");
    }

    [Fact]
    public void ACardAtTheEndOfItsColumnAlready_AColumnThatIsNotThere_OrACardThatIsNotThere_ChangesNothing()
    {
        var columns = Columns([1, 2], [3]);

        CardMoves.ToEndOf(columns, 2, 0).Should().BeFalse();
        CardMoves.ToEndOf(columns, 1, 2).Should().BeFalse();
        CardMoves.ToEndOf(columns, 1, -1).Should().BeFalse();
        CardMoves.ToEndOf(columns, 9, 1).Should().BeFalse();

        Shown(columns).Should().Be("1,2 | 3");
    }

    [Fact]
    public void ACard_MovesOnePlaceUpOrDownItsColumn_AndStaysAtTheColumnsEnds()
    {
        var columns = Columns([1, 2, 3], [4]);

        CardMoves.Towards(columns, 1, CardDirection.Down).Should().BeTrue();
        Shown(columns).Should().Be("2,1,3 | 4");

        CardMoves.Towards(columns, 3, CardDirection.Up).Should().BeTrue();
        Shown(columns).Should().Be("2,3,1 | 4");

        CardMoves.Towards(columns, 2, CardDirection.Up).Should().BeFalse();
        CardMoves.Towards(columns, 1, CardDirection.Down).Should().BeFalse();
        CardMoves.Towards(columns, 4, CardDirection.Up).Should().BeFalse();
        CardMoves.Towards(columns, 4, CardDirection.Down).Should().BeFalse();
        Shown(columns).Should().Be("2,3,1 | 4");
    }

    [Fact]
    public void ACard_MovesIntoTheColumnBesideIt_AtTheHeightItHas_OrAtThatColumnsEndWhenItIsShorter()
    {
        var columns = Columns([1, 2, 3], [4, 5, 6], []);

        CardMoves.Towards(columns, 2, CardDirection.Right).Should().BeTrue();
        Shown(columns).Should().Be("1,3 | 4,2,5,6 | ");

        CardMoves.Towards(columns, 6, CardDirection.Right).Should().BeTrue();
        Shown(columns).Should().Be("1,3 | 4,2,5 | 6");

        CardMoves.Towards(columns, 5, CardDirection.Left).Should().BeTrue();
        Shown(columns).Should().Be("1,3,5 | 4,2 | 6");

        CardMoves.Towards(columns, 4, CardDirection.Left).Should().BeTrue();
        Shown(columns).Should().Be("4,1,3,5 | 2 | 6");
    }

    [Fact]
    public void ACardInTheFirstColumn_DoesNotMoveLeft_NorOneInTheLastRight_NorOneThatIsNotThereAnywhere()
    {
        var columns = Columns([1], [2]);

        CardMoves.Towards(columns, 1, CardDirection.Left).Should().BeFalse();
        CardMoves.Towards(columns, 2, CardDirection.Right).Should().BeFalse();
        CardMoves.Towards(columns, 9, CardDirection.Right).Should().BeFalse();
        CardMoves.Towards(columns, 9, CardDirection.Up).Should().BeFalse();

        Shown(columns).Should().Be("1 | 2");
    }

    private static List<List<int>> Columns(params List<int>[] columns) => [.. columns];

    // The columns as one line, "1,2 | 3": a failure then shows where every card is.
    private static string Shown(List<List<int>> columns) => string.Join(" | ", columns.Select(column => string.Join(',', column)));
}