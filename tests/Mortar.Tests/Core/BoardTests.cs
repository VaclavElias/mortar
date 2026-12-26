namespace Mortar.Tests.Core;

/// <summary>
/// The board as the cards page holds it: each item once, by its id, whatever cards show it, and the cards in
/// their columns. No database is needed.
/// </summary>
public class BoardTests
{
    private const int PaintId = 7;
    private const int BrushesId = 8;
    private const int FillerId = 9;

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

    [Fact]
    public void ABoardReadAgain_KeepsEveryItemWhereItIsShown_AndSaysWhatIsStoredNow()
    {
        var shown = CreateBoard();

        // The paint was ticked and renamed elsewhere: a fresh page has it under the brushes.
        var read = CreateBoard(shopping: [BrushesId, PaintId], paint: new BoardItem(PaintId, "Buy grey paint", "", true, true));

        var board = read.Following(shown);

        board.ItemsOn(board.Cards[1]).Select(item => item.Title).Should().Equal("Buy grey paint", "Brushes");
        board.Find(PaintId)!.IsDone.Should().BeTrue();
        board.WaitingCount.Should().Be(0);
    }

    [Fact]
    public void AnItemThatLeftACard_Goes_AndANewOneComesInWhereTheCardHasIt()
    {
        var shown = CreateBoard();
        var read = CreateBoard(shopping: [FillerId, BrushesId], homeDiy: [], filler: true);

        var board = read.Following(shown);

        board.ItemsOn(board.Cards[1]).Select(item => item.Id).Should().Equal(FillerId, BrushesId);
        board.ItemsOn(board.Cards[2]).Should().BeEmpty();
    }

    [Fact]
    public void AnItemThatIsHeldBack_WaitsOnEveryCardItIsNewTo_AndIsCountedOnce()
    {
        var shown = CreateBoard();
        var read = CreateBoard(shopping: [FillerId, PaintId, BrushesId], homeDiy: [FillerId, PaintId], filler: true);

        var board = read.Following(shown, new HashSet<int> { FillerId, PaintId });

        // The paint is held too, and stays: it is shown already.
        board.ItemsOn(board.Cards[1]).Select(item => item.Id).Should().Equal(PaintId, BrushesId);
        board.ItemsOn(board.Cards[2]).Select(item => item.Id).Should().Equal(PaintId);
        board.WaitingCount.Should().Be(1);

        // Asked for, it comes in where a fresh page has it.
        var asked = read.Following(board);

        asked.ItemsOn(asked.Cards[1]).Select(item => item.Id).Should().Equal(FillerId, PaintId, BrushesId);
        asked.ItemsOn(asked.Cards[2]).Select(item => item.Id).Should().Equal(FillerId, PaintId);
        asked.WaitingCount.Should().Be(0);
    }

    [Fact]
    public void ACardThatIsNew_ShowsAllItHas_AndTheCardsGoWhereTheyWereRead()
    {
        var shown = new Board([new BoardCard { ProjectId = 1, Name = "Inbox", IsInbox = true, Role = ProjectRole.Owner }], []);
        var arrangement = new CardArrangement { Id = 1, UserId = 1, ColumnCount = 2, Columns = "[[3],[1,2]]", ChangedAt = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc) };
        var read = CreateBoard(new CardPlaces(null, [1, 2, 3], [arrangement]));

        var board = read.Following(shown, new HashSet<int> { PaintId });

        // Shopping was not shown, so the paint is not new to a card the user looks at: nothing of it waits.
        board.ItemsOn(board.Cards.Single(card => card.Name == "Shopping")).Select(item => item.Id).Should().Equal(PaintId, BrushesId);
        board.WaitingCount.Should().Be(0);
        Shown(board, 2).Should().Be("Home DIY | Inbox, Shopping");
        board.IsArranged(2).Should().BeTrue();
    }

    // The columns as one line, "Inbox, Home DIY | Shopping": a failure then shows where every card is.
    private static string Shown(Board board, int columnCount) =>
        string.Join(" | ", board.ColumnsFor(columnCount).Select(column => string.Join(", ", column.Select(card => card.Name))));

    // The paint is on Shopping and on Home DIY, with the "urgent" of each; the brushes are on Shopping alone.
    // A test that reads the board again says what the two cards hold by then, and what the paint says.
    private static Board CreateBoard(CardPlaces? places = null, IReadOnlyList<int>? shopping = null, IReadOnlyList<int>? homeDiy = null, BoardItem? paint = null, bool filler = false) => new(
        [
            new BoardCard { ProjectId = 1, Name = "Inbox", IsInbox = true, Role = ProjectRole.Owner },
            new BoardCard
            {
                ProjectId = 2,
                Name = "Shopping",
                Role = ProjectRole.Editor,
                ItemIds = shopping ?? [PaintId, BrushesId],
                Labels = new Dictionary<int, IReadOnlyList<ItemLabel>> { [PaintId] = [new ItemLabel(1, 2, "urgent", Colour.River)] }
            },
            new BoardCard
            {
                ProjectId = 3,
                Name = "Home DIY",
                Role = ProjectRole.Viewer,
                ItemIds = homeDiy ?? [PaintId],
                Labels = new Dictionary<int, IReadOnlyList<ItemLabel>> { [PaintId] = [new ItemLabel(2, 3, "urgent", Colour.Ivy)] }
            }
        ],
        [
            paint ?? new BoardItem(PaintId, "Buy white paint", "Two tins.", false, true),
            new BoardItem(BrushesId, "Brushes", "", false, true),
            .. filler ? [new BoardItem(FillerId, "Filler", "", false, true)] : Array.Empty<BoardItem>()
        ],
        places);
}