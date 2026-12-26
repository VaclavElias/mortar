namespace Mortar.Tests.Services;

/// <summary>
/// Where the user puts the cards of the cards page: an arrangement for each number of columns, of all the cards
/// and of each view, stored whole when a card is moved and read back by <see cref="BoardQueries"/>. The rules of
/// placing are in <c>CardPlacesTests</c> and <c>CardMovesTests</c>, without a database.
/// </summary>
public class CardArrangementServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly ArrangementKey _two = new(null, 2);
    private static readonly ArrangementKey _three = new(null, 3);
    private static readonly ArrangementKey _four = new(null, 4);

    [Fact]
    public async Task UntilACardIsMoved_NothingIsStored_AndTheCardsAreDealtAtEveryWidth()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);

        var board = await desk.BoardAsync(null, token);

        board.HasArrangements.Should().BeFalse();
        desk.Shown(board, 3).Should().Be("Inbox, Cabin | Allotment, Den | Boat");
        desk.Shown(board, 2).Should().Be("Inbox, Boat, Den | Allotment, Cabin");
        (await desk.StoredAsync(token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AMove_StoresTheWholeArrangementAsItIsShown_ForThatNumberOfColumnsAlone()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        var changes = desk.CountChanges();

        // A card dropped on another takes its place, and that card and those below it move down.
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Allotment, token);

        var board = await desk.BoardAsync(null, token);

        desk.Shown(board, 3).Should().Be("Inbox, Cabin | Den, Allotment | Boat");
        board.IsArranged(3).Should().BeTrue();
        board.IsArranged(2).Should().BeFalse();
        (await desk.StoredAsync(token)).Should().Equal($"all 3 [[{desk.Inbox},{desk.Cabin}],[{desk.Den},{desk.Allotment}],[{desk.Boat}]]");
        changes().Should().Equal(DataChange.CardsArranged);
    }

    [Fact]
    public async Task AWidthWithNoArrangement_IsDealtFromTheOneChangedLast_AndEachWidthKeepsItsOwn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);

        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Inbox, token);

        // Three columns read across give the order the other widths are dealt in: the inbox is a card like the
        // others, and went where it was pushed.
        var board = await desk.BoardAsync(null, token);
        desk.Shown(board, 3).Should().Be("Den, Inbox, Cabin | Allotment | Boat");
        desk.Shown(board, 2).Should().Be("Den, Boat, Cabin | Allotment, Inbox");
        board.Cards.Select(card => card.Name).Should().Equal("Den", "Allotment", "Boat", "Inbox", "Cabin");

        // Two columns get an arrangement of their own, which is now the one changed last; three keep theirs.
        await desk.Arrangements.MoveToEndAsync(_two, desk.Den, 1, token);

        board = await desk.BoardAsync(null, token);
        desk.Shown(board, 2).Should().Be("Boat, Cabin | Allotment, Inbox, Den");
        desk.Shown(board, 3).Should().Be("Den, Inbox, Cabin | Allotment | Boat");
        desk.Shown(board, 4).Should().Be("Boat, Den | Allotment | Cabin | Inbox");
        (await desk.StoredAsync(token)).Should().HaveCount(2);
    }

    [Fact]
    public async Task ACard_GoesToTheEndOfAColumn_AnEmptyOneIncluded_AndStepsUpDownLeftAndRight()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        var six = new ArrangementKey(null, 6);

        // Five cards in six columns leave the last one empty.
        desk.Shown(await desk.BoardAsync(null, token), 6).Should().Be("Inbox | Allotment | Boat | Cabin | Den | ");

        await desk.Arrangements.MoveToEndAsync(six, desk.Inbox, 5, token);
        await desk.Arrangements.MoveToEndAsync(six, desk.Allotment, 5, token);
        desk.Shown(await desk.BoardAsync(null, token), 6).Should().Be(" |  | Boat | Cabin | Den | Inbox, Allotment");

        await desk.Arrangements.MoveAsync(six, desk.Allotment, CardDirection.Up, token);
        await desk.Arrangements.MoveAsync(six, desk.Boat, CardDirection.Right, token);
        await desk.Arrangements.MoveAsync(six, desk.Boat, CardDirection.Down, token);
        await desk.Arrangements.MoveAsync(six, desk.Den, CardDirection.Left, token);

        // The den went left at the height it had, the top, and so above the two that were there.
        desk.Shown(await desk.BoardAsync(null, token), 6).Should().Be(" |  |  | Den, Cabin, Boat |  | Allotment, Inbox");
    }

    [Fact]
    public async Task AMoveThatChangesNothing_StoresNothing_AndSaysNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await using var stranger = await DeskAsync(token);
        var changes = desk.CountChanges();

        // Onto itself, at the edge it is moved towards, to a column that is not there, a card or a place that is
        // somebody else's, and a card that is at the end of its column already.
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Den, token);
        await desk.Arrangements.MoveAsync(_three, desk.Inbox, CardDirection.Up, token);
        await desk.Arrangements.MoveAsync(_three, desk.Inbox, CardDirection.Left, token);
        await desk.Arrangements.MoveAsync(_three, desk.Boat, CardDirection.Right, token);
        await desk.Arrangements.MoveAsync(_three, desk.Boat, CardDirection.Down, token);
        await desk.Arrangements.MoveToEndAsync(_three, desk.Den, 3, token);
        await desk.Arrangements.MoveToEndAsync(_three, desk.Den, 1, token);
        await desk.Arrangements.MoveOntoAsync(_three, stranger.Den, desk.Inbox, token);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, stranger.Inbox, token);
        await desk.Arrangements.ResetAsync(_three, token);

        (await desk.StoredAsync(token)).Should().BeEmpty();
        (await stranger.StoredAsync(token)).Should().BeEmpty();
        changes().Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(13)]
    public async Task ANumberOfColumnsThatNoWindowShows_IsRefused(int columnCount)
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);

        var act = () => desk.Arrangements.MoveToEndAsync(new ArrangementKey(null, columnCount), desk.Den, 0, token);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task AReset_ForgetsTheArrangementShown_AndTheCardsAreDealtAgainFromTheOneChangedLast()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Inbox, token);
        await desk.Arrangements.MoveToEndAsync(_two, desk.Den, 1, token);
        var changes = desk.CountChanges();

        await desk.Arrangements.ResetAsync(_two, token);

        var board = await desk.BoardAsync(null, token);
        board.IsArranged(2).Should().BeFalse();
        board.IsArranged(3).Should().BeTrue();
        desk.Shown(board, 2).Should().Be("Den, Boat, Cabin | Allotment, Inbox");
        desk.Shown(board, 3).Should().Be("Den, Inbox, Cabin | Allotment | Boat");
        changes().Should().Equal(DataChange.CardsArranged);

        // With the last one gone the cards are back in the order they came in.
        await desk.Arrangements.ResetAsync(_three, token);

        board = await desk.BoardAsync(null, token);
        board.HasArrangements.Should().BeFalse();
        desk.Shown(board, 3).Should().Be("Inbox, Cabin | Allotment, Den | Boat");
        (await desk.StoredAsync(token)).Should().BeEmpty();
    }

    [Fact]
    public async Task ANewProject_GoesToTheBottomOfTheColumnWithTheFewestCards_AndMovesNoOther()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Inbox, token);

        await desk.Projects.CreateAsync("Echo", token);
        await desk.Projects.CreateAsync("Farm", token);

        var board = await desk.BoardAsync(null, token);
        desk.Shown(board, 3).Should().Be("Den, Inbox, Cabin | Allotment, Echo | Boat, Farm");

        // Where nothing is arranged they are the last to be dealt.
        board.Cards.Select(card => card.Name).Should().Equal("Den", "Allotment", "Boat", "Inbox", "Cabin", "Echo", "Farm");

        // The arrangement holds them once a card is moved, each where it was shown.
        await desk.Arrangements.MoveAsync(_three, desk.Boat, CardDirection.Down, token);

        (await desk.StoredAsync(token)).Should().ContainSingle().Which.Should().EndWith($",[{desk.Farm(board)},{desk.Boat}]]");
    }

    [Fact]
    public async Task ADeletedProject_LeavesTheOthersWhereTheyAre()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Inbox, token);

        await desk.Projects.DeleteAsync(desk.Allotment, token);

        // The middle column is empty and stays: no card moves to fill it.
        desk.Shown(await desk.BoardAsync(null, token), 3).Should().Be("Den, Inbox, Cabin |  | Boat");

        await desk.Arrangements.MoveAsync(_three, desk.Cabin, CardDirection.Right, token);

        (await desk.StoredAsync(token)).Should().Equal($"all 3 [[{desk.Den},{desk.Inbox}],[{desk.Cabin}],[{desk.Boat}]]");
    }

    [Fact]
    public async Task AView_HasArrangementsOfItsOwn_AndStartsFromTheOneChangedLastInAllTheCards()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        var view = await desk.ViewOfAsync("Water", [desk.Boat, desk.Den, desk.Cabin], token);
        var viewTwo = new ArrangementKey(view, 2);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Inbox, token);

        // The view has the inbox and its own three, in the order all the cards have: Den, Boat, Inbox, Cabin.
        var board = await desk.BoardAsync(view, token);
        board.HasArrangements.Should().BeFalse();
        desk.Shown(board, 2).Should().Be("Den, Inbox | Boat, Cabin");

        await desk.Arrangements.MoveOntoAsync(viewTwo, desk.Cabin, desk.Den, token);

        board = await desk.BoardAsync(view, token);
        board.IsArranged(2).Should().BeTrue();
        desk.Shown(board, 2).Should().Be("Cabin, Den, Inbox | Boat");
        desk.Shown(board, 3).Should().Be("Cabin, Inbox | Boat | Den");

        // All the cards are where they were, and a later move there does not reach the view.
        await desk.Arrangements.MoveToEndAsync(_two, desk.Boat, 0, token);

        desk.Shown(await desk.BoardAsync(null, token), 3).Should().Be("Den, Inbox, Cabin | Allotment | Boat");
        desk.Shown(await desk.BoardAsync(view, token), 3).Should().Be("Cabin, Inbox | Boat | Den");
        (await desk.StoredAsync(token)).Should().HaveCount(3).And.Contain($"view 2 [[{desk.Cabin},{desk.Den},{desk.Inbox}],[{desk.Boat}]]");

        // Resetting the view's leaves those of all the cards.
        await desk.Arrangements.ResetAsync(viewTwo, token);

        (await desk.StoredAsync(token)).Should().HaveCount(2).And.OnlyContain(stored => stored.StartsWith("all"));
    }

    [Fact]
    public async Task AProjectTakenOutOfAView_LeavesItsArrangement_AndOnePutInGoesToTheShortestColumn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        var view = await desk.ViewOfAsync("Water", [desk.Boat, desk.Den, desk.Cabin], token);
        var viewTwo = new ArrangementKey(view, 2);
        await desk.Arrangements.MoveOntoAsync(viewTwo, desk.Cabin, desk.Inbox, token);
        desk.Shown(await desk.BoardAsync(view, token), 2).Should().Be("Cabin, Inbox | Boat, Den");

        await desk.Views.SetProjectAsync(view, desk.Cabin, false, token);
        await desk.Views.SetProjectAsync(view, desk.Allotment, true, token);

        desk.Shown(await desk.BoardAsync(view, token), 2).Should().Be("Inbox, Allotment | Boat, Den");

        // Back in the view, the card is where the arrangement still holds it, and the one that was put in goes
        // to the shorter column again, the first of two that are as short.
        await desk.Views.SetProjectAsync(view, desk.Cabin, true, token);

        desk.Shown(await desk.BoardAsync(view, token), 2).Should().Be("Cabin, Inbox, Allotment | Boat, Den");
    }

    [Fact]
    public async Task ADeletedView_TakesItsArrangements_AndAViewThatIsGoneOrSomebodyElses_HasNoneToChange()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await using var stranger = await DeskAsync(token);
        var view = await desk.ViewOfAsync("Water", [desk.Boat, desk.Den], token);
        var viewTwo = new ArrangementKey(view, 2);
        await desk.Arrangements.MoveOntoAsync(viewTwo, desk.Den, desk.Inbox, token);
        await desk.Arrangements.MoveOntoAsync(_two, desk.Den, desk.Inbox, token);

        // Somebody else's view takes no arrangement, of that user's cards or of the stranger's own.
        await stranger.Arrangements.MoveOntoAsync(viewTwo, stranger.Den, stranger.Inbox, token);
        await stranger.Arrangements.ResetAsync(viewTwo, token);

        (await desk.StoredAsync(token)).Should().HaveCount(2);
        (await stranger.StoredAsync(token)).Should().BeEmpty();

        await desk.Views.DeleteAsync(view, token);
        await desk.Arrangements.MoveOntoAsync(viewTwo, desk.Boat, desk.Inbox, token);

        (await desk.StoredAsync(token)).Should().ContainSingle().Which.Should().StartWith("all 2 ");
    }

    [Fact]
    public async Task AMember_ArrangesASharedProjectAmongTheirOwnCards_AndItStaysWhereItIsForTheOwner()
    {
        var token = TestContext.Current.CancellationToken;
        await using var owner = await DeskAsync(token);
        await using var member = await DeskAsync(token);
        await database.AddMemberAsync(owner.Boat, member.User.Id, ProjectRole.Viewer, token);
        await owner.Arrangements.MoveOntoAsync(_two, owner.Boat, owner.Inbox, token);

        // The shared card is the member's last, and goes where the member puts it.
        var board = await member.BoardAsync(null, token);
        board.HasArrangements.Should().BeFalse();
        board.ColumnsFor(1)[0].Select(card => card.ProjectId).Should().Equal(member.Inbox, member.Allotment, member.Boat, member.Cabin, member.Den, owner.Boat);

        await member.Arrangements.MoveOntoAsync(_two, owner.Boat, member.Inbox, token);

        (await member.BoardAsync(null, token)).ColumnsFor(2)[0].Select(card => card.ProjectId).Should().Equal(owner.Boat, member.Inbox, member.Boat, member.Den);
        owner.Shown(await owner.BoardAsync(null, token), 2).Should().Be("Boat, Inbox, Den | Allotment, Cabin");

        // A member who left has the card no more, and the arrangement shows the others as they were.
        await member.Sharing.LeaveAsync(owner.Boat, token);

        member.Shown(await member.BoardAsync(null, token), 2).Should().Be("Inbox, Boat, Den | Allotment, Cabin");
    }

    [Fact]
    public async Task TheFirstMove_MadeInTwoWindowsAtOnce_BeforeARowExists_EndsInOneRowWithBothMoves()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await using var otherWindow = database.CreateServicesFor(desk.User);

        // The other window stores its move after this one has read that there is no row and before it writes its own.
        var other = new BeforeCommand(IsArrangementInsert, () => otherWindow.GetRequiredService<CardArrangementService>().MoveToEndAsync(_three, desk.Boat, 0, token));
        await using var window = database.CreateServicesFor(desk.User, other);

        await window.GetRequiredService<CardArrangementService>().MoveOntoAsync(_three, desk.Den, desk.Allotment, token);

        other.Matches.Should().Be(1, "the row was made by the other window, so the second try changed it and added none");
        desk.Shown(await desk.BoardAsync(null, token), 3).Should().Be("Inbox, Cabin, Boat | Den, Allotment | ");
        (await desk.StoredAsync(token)).Should().Equal($"all 3 [[{desk.Inbox},{desk.Cabin},{desk.Boat}],[{desk.Den},{desk.Allotment}],[]]");
    }

    [Fact]
    public async Task AMove_MadeWhileAnotherWindowChangesTheSameArrangement_IsAppliedToWhatIsStoredByThen()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await using var otherWindow = database.CreateServicesFor(desk.User);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Allotment, token);

        var other = new BeforeCommand(IsArrangementUpdate, () => otherWindow.GetRequiredService<CardArrangementService>().MoveToEndAsync(_three, desk.Boat, 0, token));
        await using var window = database.CreateServicesFor(desk.User, other);

        // This window read "Inbox, Cabin | Den, Allotment | Boat"; by the time it writes, the boat is in the first column.
        await window.GetRequiredService<CardArrangementService>().MoveAsync(_three, desk.Cabin, CardDirection.Right, token);

        other.Matches.Should().Be(2, "the first write found the row changed and was refused, and the second went through");
        desk.Shown(await desk.BoardAsync(null, token), 3).Should().Be("Inbox, Boat | Den, Cabin, Allotment | ");
        (await desk.StoredAsync(token)).Should().ContainSingle();
    }

    [Fact]
    public async Task AMove_MadeWhileAnotherWindowResetsTheArrangement_IsAppliedToTheCardsAsTheyAreDealtThen()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await using var otherWindow = database.CreateServicesFor(desk.User);
        await desk.Arrangements.MoveOntoAsync(_three, desk.Den, desk.Inbox, token);

        var other = new BeforeCommand(IsArrangementUpdate, () => otherWindow.GetRequiredService<CardArrangementService>().ResetAsync(_three, token));
        await using var window = database.CreateServicesFor(desk.User, other);

        await window.GetRequiredService<CardArrangementService>().MoveAsync(_three, desk.Boat, CardDirection.Left, token);

        // Dealt, the cards are "Inbox, Cabin | Allotment, Den | Boat", and the boat goes left at the top.
        desk.Shown(await desk.BoardAsync(null, token), 3).Should().Be("Inbox, Cabin | Boat, Allotment, Den | ");
        (await desk.StoredAsync(token)).Should().ContainSingle();
    }

    [Fact]
    public async Task TwoUsers_EachHaveTheirOwnArrangements()
    {
        var token = TestContext.Current.CancellationToken;
        await using var desk = await DeskAsync(token);
        await using var stranger = await DeskAsync(token);

        await desk.Arrangements.MoveOntoAsync(_four, desk.Den, desk.Inbox, token);

        (await stranger.BoardAsync(null, token)).HasArrangements.Should().BeFalse();
        (await stranger.StoredAsync(token)).Should().BeEmpty();
        (await desk.StoredAsync(token)).Should().ContainSingle();
    }

    // A command that adds an arrangement's row, and one that writes to a row that is there, each sent by a save.
    // The whole statement is named: an update reads the new version back as "INSERTED", which is no insert.
    private static bool IsArrangementInsert(string commandText) => commandText.Contains("INSERT INTO [CardArrangements]", StringComparison.Ordinal);

    private static bool IsArrangementUpdate(string commandText) => commandText.Contains("UPDATE [CardArrangements]", StringComparison.Ordinal);

    // A new user with four projects, made in the order of their names: Allotment, Boat, Cabin and Den.
    private async Task<Desk> DeskAsync(CancellationToken token)
    {
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        var projects = services.GetRequiredService<ProjectService>();
        var ids = new Dictionary<string, int>();

        foreach (var name in (string[])["Allotment", "Boat", "Cabin", "Den"])
        {
            ids[name] = (await projects.CreateAsync(name, token)).Id;
        }

        await using var context = database.CreateContext();

        ids["Inbox"] = await context.Projects.Where(project => project.OwnerId == user.Id && project.IsInbox).Select(project => project.Id).SingleAsync(token);

        return new Desk(database, services, user, ids);
    }

    private sealed record Desk(DatabaseFixture Database, ServiceProvider Services, User User, Dictionary<string, int> Ids) : IAsyncDisposable
    {
        public int Inbox => Ids["Inbox"];

        public int Allotment => Ids["Allotment"];

        public int Boat => Ids["Boat"];

        public int Cabin => Ids["Cabin"];

        public int Den => Ids["Den"];

        public CardArrangementService Arrangements => Services.GetRequiredService<CardArrangementService>();

        public ProjectService Projects => Services.GetRequiredService<ProjectService>();

        public ViewService Views => Services.GetRequiredService<ViewService>();

        public SharingService Sharing => Services.GetRequiredService<SharingService>();

        public Task<Board> BoardAsync(int? viewId, CancellationToken token) => Services.GetRequiredService<BoardQueries>().GetAsync(viewId, token);

        public int Farm(Board board) => board.Cards.Single(card => card.Name == "Farm").ProjectId;

        // The columns as one line, by the cards' names, "Inbox, Cabin | Allotment, Den | Boat": a failure then shows where every card is.
        public string Shown(Board board, int columnCount) =>
            string.Join(" | ", board.ColumnsFor(columnCount).Select(column => string.Join(", ", column.Select(card => card.Name))));

        // What is stored of the user's arrangements, a line each: "all 3 [[1,2],[3],[]]" or "view 2 [[1],[2]]".
        public async Task<List<string>> StoredAsync(CancellationToken token)
        {
            await using var context = Database.CreateContext();

            var stored = await context.CardArrangements.AsNoTracking().Where(arrangement => arrangement.UserId == User.Id).OrderBy(arrangement => arrangement.Id).ToListAsync(token);

            return stored.ConvertAll(arrangement => $"{(arrangement.ViewId is null ? "all" : "view")} {arrangement.ColumnCount} {arrangement.Columns}");
        }

        public async Task<int> ViewOfAsync(string name, int[] projectIds, CancellationToken token)
        {
            var view = await Views.CreateAsync(name, token);

            foreach (var projectId in projectIds)
            {
                await Views.SetProjectAsync(view.Id, projectId, true, token);
            }

            return view.Id;
        }

        // The kinds of change the user's services say from now on, in their order.
        public Func<List<DataChange>> CountChanges()
        {
            var said = new List<DataChange>();
            Services.GetRequiredService<ChangeNotifier>().Changed += notice => said.Add(notice.Kind);

            return () => said;
        }

        public ValueTask DisposeAsync() => Services.DisposeAsync();
    }
}