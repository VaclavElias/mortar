namespace Mortar.Tests.Services;

/// <summary>
/// The board as the cards page holds it: each item once, by its id, whatever cards show it. No database is needed.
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
    public void AMove_GoesPastTheCardsShown_AndNeverToTheInboxsPlace()
    {
        var board = CreateBoard();
        var (inbox, shopping, homeDiy) = (board.Cards[0], board.Cards[1], board.Cards[2]);

        board.Before(shopping).Should().BeNull();
        board.After(shopping).Should().Be(homeDiy);
        board.Before(homeDiy).Should().Be(shopping);
        board.After(homeDiy).Should().BeNull();
        board.Before(inbox).Should().BeNull();
        board.Before(new BoardCard { ProjectId = 99, Name = "Not on the board" }).Should().BeNull();
        board.After(new BoardCard { ProjectId = 99, Name = "Not on the board" }).Should().BeNull();
    }

    [Fact]
    public void ACard_ShowsTheLabelsOfItsOwnProject_AndNoneOnAnItemThatHasNone()
    {
        var board = CreateBoard();
        var shopping = board.Cards[1];
        var homeDiy = board.Cards[2];

        shopping.LabelsOf(PaintId).Should().Equal(new BoardLabel(1, "urgent", Colour.River));
        homeDiy.LabelsOf(PaintId).Should().Equal(new BoardLabel(2, "urgent", Colour.Ivy));
        shopping.LabelsOf(BrushesId).Should().BeEmpty();
    }

    // The paint is on Shopping and on Home DIY, with the "urgent" of each; the brushes are on Shopping alone.
    private static Board CreateBoard() => new(
        [
            new BoardCard { ProjectId = 1, Name = "Inbox", IsInbox = true, Role = ProjectRole.Owner },
            new BoardCard
            {
                ProjectId = 2,
                Name = "Shopping",
                Role = ProjectRole.Editor,
                ItemIds = [PaintId, BrushesId],
                Labels = new Dictionary<int, IReadOnlyList<BoardLabel>> { [PaintId] = [new BoardLabel(1, "urgent", Colour.River)] }
            },
            new BoardCard
            {
                ProjectId = 3,
                Name = "Home DIY",
                Role = ProjectRole.Viewer,
                ItemIds = [PaintId],
                Labels = new Dictionary<int, IReadOnlyList<BoardLabel>> { [PaintId] = [new BoardLabel(2, "urgent", Colour.Ivy)] }
            }
        ],
        [
            new BoardItem(PaintId, "Buy white paint", "Two tins.", false, true),
            new BoardItem(BrushesId, "Brushes", "", false, true)
        ]);
}