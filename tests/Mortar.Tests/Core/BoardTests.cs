namespace Mortar.Tests.Core;

/// <summary>
/// The board as the cards page holds it: each item once, by its id, whatever cards show it, and the cards in
/// their columns. No database is needed.
/// </summary>
public class BoardTests
{
    private const int PaintId = 7;
    private const int BrushesId = 8;

    [Fact]
    public void ATick_ShowsOnEveryCardThatHasTheItem_AndMovesNoRow()
    {
        var board = CreateBoard();
        var shopping = board.Cards[1];
        var homeDiy = board.Cards[2];

        var changed = board.Apply(new ItemDoneResult(ChangeOutcome.Saved, PaintId, true));

        changed.Should().BeTrue();
        board.ItemsOn(shopping).Select(item => (item.Id, item.IsDone)).Should().Equal((PaintId, true), (BrushesId, false));
        board.ItemsOn(homeDiy).Select(item => (item.Id, item.IsDone)).Should().Equal((PaintId, true));
        board.Find(PaintId)!.Title.Should().Be("Buy white paint");
    }

    [Fact]
    public void TheSameAnswer_TakenInTwice_ChangesNothingTheSecondTime()
    {
        var board = CreateBoard();
        var answer = new ItemDoneResult(ChangeOutcome.Saved, PaintId, true);

        board.Apply(answer).Should().BeTrue();
        board.Apply(answer).Should().BeFalse();
        board.Apply(new ItemDoneResult(ChangeOutcome.Unchanged, PaintId, true)).Should().BeFalse();

        board.Find(PaintId)!.IsDone.Should().BeTrue();
    }

    [Fact]
    public void AnAnswerThatSaysNothingOfWhatIsStored_OrIsForAnItemTheBoardDoesNotHold_ChangesNothing()
    {
        var board = CreateBoard();

        board.Apply(new ItemDoneResult(ChangeOutcome.ReadOnly, PaintId)).Should().BeFalse();
        board.Apply(new ItemDoneResult(ChangeOutcome.Unavailable, PaintId)).Should().BeFalse();
        board.Apply(new ItemDoneResult(ChangeOutcome.Saved, 99, true)).Should().BeFalse();

        board.Find(PaintId)!.IsDone.Should().BeFalse();
        board.Find(99).Should().BeNull();
    }

    [Fact]
    public void AnItemTickedElsewhere_IsDoneHereToo_OnceTheAnswerSaysSo()
    {
        var board = CreateBoard();

        board.Apply(new ItemDoneResult(ChangeOutcome.Unchanged, PaintId, true)).Should().BeTrue();

        board.Find(PaintId)!.IsDone.Should().BeTrue();
    }

    [Fact]
    public void WithNothingArranged_TheCardsAreDealtAsTheyAreGiven_AtEveryWidth()
    {
        var board = CreateBoard();

        board.HasArrangements.Should().BeFalse();
        board.IsArranged(2).Should().BeFalse();
        board.Cards.Select(card => card.Name).Should().Equal("Inbox", "Shopping", "Home DIY");
        Shown(board, 2).Should().Be("Inbox, Home DIY | Shopping");
        Shown(board, 4).Should().Be("Inbox | Shopping | Home DIY | ");
    }

    [Fact]
    public void TheCards_GoWhereTheArrangementOfTheWidthPutsThem_AndAnotherWidthIsDealtInItsOrder()
    {
        var arrangement = new CardArrangement { Id = 1, UserId = 1, ColumnCount = 2, Columns = "[[3],[1,2,99]]", ChangedAt = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc) };
        var board = CreateBoard(new CardPlaces(null, [1, 2, 3], [arrangement]));

        board.HasArrangements.Should().BeTrue();
        board.IsArranged(2).Should().BeTrue();
        board.IsArranged(3).Should().BeFalse();
        Shown(board, 2).Should().Be("Home DIY | Inbox, Shopping");

        // The order the cards are dealt in elsewhere is that arrangement read across, the inbox where it was put.
        board.Cards.Select(card => card.Name).Should().Equal("Home DIY", "Inbox", "Shopping");
        Shown(board, 3).Should().Be("Home DIY | Inbox | Shopping");
        Shown(board, 1).Should().Be("Home DIY, Inbox, Shopping");
    }

    [Fact]
    public void ACard_ShowsTheLabelsOfItsOwnProject_AndNoneOnAnItemThatHasNone()
    {
        var board = CreateBoard();
        var shopping = board.Cards[1];
        var homeDiy = board.Cards[2];

        shopping.LabelsOf(PaintId).Should().Equal(new ItemLabel(1, 2, "urgent", Colour.River));
        homeDiy.LabelsOf(PaintId).Should().Equal(new ItemLabel(2, 3, "urgent", Colour.Ivy));
        shopping.LabelsOf(BrushesId).Should().BeEmpty();
    }

    // The columns as one line, "Inbox, Home DIY | Shopping": a failure then shows where every card is.
    private static string Shown(Board board, int columnCount) =>
        string.Join(" | ", board.ColumnsFor(columnCount).Select(column => string.Join(", ", column.Select(card => card.Name))));

    // The paint is on Shopping and on Home DIY, with the "urgent" of each; the brushes are on Shopping alone.
    private static Board CreateBoard(CardPlaces? places = null) => new(
        [
            new BoardCard { ProjectId = 1, Name = "Inbox", IsInbox = true, Role = ProjectRole.Owner },
            new BoardCard
            {
                ProjectId = 2,
                Name = "Shopping",
                Role = ProjectRole.Editor,
                ItemIds = [PaintId, BrushesId],
                Labels = new Dictionary<int, IReadOnlyList<ItemLabel>> { [PaintId] = [new ItemLabel(1, 2, "urgent", Colour.River)] }
            },
            new BoardCard
            {
                ProjectId = 3,
                Name = "Home DIY",
                Role = ProjectRole.Viewer,
                ItemIds = [PaintId],
                Labels = new Dictionary<int, IReadOnlyList<ItemLabel>> { [PaintId] = [new ItemLabel(2, 3, "urgent", Colour.Ivy)] }
            }
        ],
        [
            new BoardItem(PaintId, "Buy white paint", "Two tins.", false, true),
            new BoardItem(BrushesId, "Brushes", "", false, true)
        ],
        places);
}