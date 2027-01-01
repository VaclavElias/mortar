namespace Mortar.Tests.Services;

/// <summary>
/// Moving a subtask: under another item, to another place among its siblings, and back to an item of its own;
/// and an item made a subtask, which is refused while it holds more than a subtask can. Two changes that meet
/// are made to meet with <see cref="BeforeCommand"/>.
/// </summary>
public class SubtaskMoveTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ASubtask_MovesUnderAnotherItem_AndToAnotherPlaceAmongItsSiblings()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var items = services.GetRequiredService<ItemService>();
        var subtasks = services.GetRequiredService<SubtaskService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var paint = await items.CaptureAsync("Paint the shed", token);
        var roof = await items.CaptureAsync("Mend the roof", token);
        var sand = (await subtasks.AddAsync(paint.Id, "Sand the door", token))!;
        var coat = (await subtasks.AddAsync(paint.Id, "First coat", token))!;
        var tidy = (await subtasks.AddAsync(paint.Id, "Tidy up", token))!;
        var felt = (await subtasks.AddAsync(roof.Id, "Order the felt", token))!;
        var announced = new List<ChangeNotice>();
        services.GetRequiredService<ChangeNotifier>().Changed += announced.Add;

        (await subtasks.MoveUnderAsync(sand.Id, roof.Id, null, token)).Should().Be(SubtaskMove.Moved);

        announced.Should().ContainSingle().Which.Should().Match<ChangeNotice>(notice => notice.Kind == DataChange.Items && notice.ItemIds.Contains(paint.Id) && notice.ItemIds.Contains(roof.Id));
        (await queries.GetAsync(roof.Id, token))!.Subtasks.Should().Equal(felt, sand);
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().Equal(coat, tidy);

        // Before another, at the top as well, and with none named below them all.
        (await subtasks.MoveUnderAsync(sand.Id, roof.Id, felt.Id, token)).Should().Be(SubtaskMove.Moved);
        (await subtasks.MoveUnderAsync(tidy.Id, roof.Id, felt.Id, token)).Should().Be(SubtaskMove.Moved);
        (await queries.GetAsync(roof.Id, token))!.Subtasks.Should().Equal(sand, tidy, felt);
        (await subtasks.MoveUnderAsync(sand.Id, roof.Id, null, token)).Should().Be(SubtaskMove.Moved);
        (await queries.GetAsync(roof.Id, token))!.Subtasks.Should().Equal(tidy, felt, sand);

        // What is there already is not written, and says nothing.
        announced.Clear();

        (await subtasks.MoveUnderAsync(sand.Id, roof.Id, null, token)).Should().Be(SubtaskMove.Unchanged);
        (await subtasks.MoveUnderAsync(tidy.Id, roof.Id, felt.Id, token)).Should().Be(SubtaskMove.Unchanged);
        announced.Should().BeEmpty();

        // A subtask takes none, and nothing goes under itself or under what is not there.
        (await subtasks.MoveUnderAsync(coat.Id, sand.Id, null, token)).Should().Be(SubtaskMove.Unavailable);
        (await subtasks.MoveUnderAsync(coat.Id, coat.Id, null, token)).Should().Be(SubtaskMove.Unavailable);
        (await subtasks.MoveUnderAsync(coat.Id, int.MaxValue, null, token)).Should().Be(SubtaskMove.Unavailable);
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().Equal(coat);
    }

    [Fact]
    public async Task AnItem_BecomesASubtask_UnlessItHoldsMoreThanASubtaskCan()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var items = services.GetRequiredService<ItemService>();
        var subtasks = services.GetRequiredService<SubtaskService>();
        var placements = services.GetRequiredService<ItemPlacementService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var shed = await services.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var later = await services.GetRequiredService<LabelService>().CreateAsync(shed.Id, "later", Colour.Slate, token);
        var paint = await items.CaptureAsync("Paint the shed", token);
        var withNotes = await items.CaptureAsync("Buy the paint", shed.Id, token);
        var withLabel = await items.CaptureAsync("Borrow a ladder", shed.Id, token);
        var inTwo = await items.CaptureAsync("Clear the path", shed.Id, token);
        var withSubtasks = await items.CaptureAsync("Mend the roof", shed.Id, token);
        var plain = await items.CaptureAsync("Sand the door", shed.Id, token);
        await items.RewriteAsync(withNotes, "Buy the paint", "Five litres", token);
        await placements.SetLabelAsync(withLabel.Id, later.Id, true, token);
        await placements.SetInProjectAsync(inTwo.Id, garden.Id, true, token);
        await subtasks.AddAsync(withSubtasks.Id, "Order the felt", token);
        await items.SetStarredAsync(plain.Id, true, token);
        await items.SetDoneAsync(plain.Id, true, token);

        (await subtasks.MoveUnderAsync(withNotes.Id, paint.Id, null, token)).Should().Be(SubtaskMove.HasNotes);
        (await subtasks.MoveUnderAsync(withLabel.Id, paint.Id, null, token)).Should().Be(SubtaskMove.HasLabels);
        (await subtasks.MoveUnderAsync(inTwo.Id, paint.Id, null, token)).Should().Be(SubtaskMove.InSeveralProjects);
        (await subtasks.MoveUnderAsync(withSubtasks.Id, paint.Id, null, token)).Should().Be(SubtaskMove.HasSubtasks);

        // Nothing of a refused item changed, and each refusal has its word.
        (await queries.GetProjectItemsAsync(shed.Id, token)).Should().HaveCount(5);
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().BeEmpty();
        Enum.GetValues<SubtaskMove>().Where(move => move.Refusal() is not null).Should().BeEquivalentTo([SubtaskMove.HasNotes, SubtaskMove.HasLabels, SubtaskMove.InSeveralProjects, SubtaskMove.HasSubtasks]);

        (await subtasks.MoveUnderAsync(plain.Id, paint.Id, null, token)).Should().Be(SubtaskMove.Moved);

        // It left its project and the starred list, is under its parent alone, and kept its tick.
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().Equal(new Subtask(plain.Id, "Sand the door", true));
        (await queries.GetProjectItemsAsync(shed.Id, token)).Should().HaveCount(4).And.NotContain(item => item.Id == plain.Id);
        (await queries.GetStarredAsync(token)).Should().BeEmpty();

        await using var context = database.CreateContext();

        (await context.ItemProjects.CountAsync(placement => placement.ItemId == plain.Id, token)).Should().Be(0);

        // An archived item is not taken, and an archived one is not made a subtask.
        await items.SetArchivedAsync(withSubtasks.Id, true, token);

        (await subtasks.MoveUnderAsync(withSubtasks.Id, paint.Id, null, token)).Should().Be(SubtaskMove.Unavailable);
    }

    [Fact]
    public async Task ASubtask_BecomesAnItem_WhereItsParentIs_WithItsStarBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var items = services.GetRequiredService<ItemService>();
        var subtasks = services.GetRequiredService<SubtaskService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var shed = await services.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var paint = await items.CaptureAsync("Paint the shed", shed.Id, token);
        await services.GetRequiredService<ItemPlacementService>().SetInProjectAsync(paint.Id, garden.Id, true, token);
        var sand = await items.CaptureAsync("Sand the door", token);
        await items.SetStarredAsync(sand.Id, true, token);
        await subtasks.MoveUnderAsync(sand.Id, paint.Id, null, token);
        var coat = (await subtasks.AddAsync(paint.Id, "First coat", token))!;
        var announced = new List<ChangeNotice>();
        services.GetRequiredService<ChangeNotifier>().Changed += announced.Add;

        (await subtasks.MakeItemAsync(sand.Id, token)).Should().Be(ChangeOutcome.Saved);

        announced.Should().ContainSingle().Which.ItemIds.Should().BeEquivalentTo([sand.Id, paint.Id]);
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().Equal(coat);
        (await queries.GetProjectItemsAsync(shed.Id, token)).Select(item => item.Id).Should().BeEquivalentTo([paint.Id, sand.Id]);
        (await queries.GetProjectItemsAsync(garden.Id, token)).Select(item => item.Id).Should().BeEquivalentTo([paint.Id, sand.Id]);
        (await queries.GetInboxAsync(token)).Should().BeEmpty();
        (await queries.GetStarredAsync(token)).Should().ContainSingle(item => item.Id == sand.Id);

        // Only a subtask is made an item.
        (await subtasks.MakeItemAsync(sand.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await subtasks.MakeItemAsync(paint.Id, token)).Should().Be(ChangeOutcome.Unavailable);
    }

    [Theory]
    [InlineData(ProjectRole.Viewer)]
    [InlineData(ProjectRole.Editor)]
    public async Task AMember_MovesSubtasksOfASharedProject_AsAnEditorAlone_AndNeverAcrossOwners(ProjectRole role)
    {
        var token = TestContext.Current.CancellationToken;
        await using var owner = await database.SignInNewUserAsync(token);
        var (member, memberUser) = await database.CreateServicesForNewUserAsync(token);
        await using var memberDisposal = member;
        var project = await owner.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        await database.AddMemberAsync(project.Id, memberUser.Id, role, token);
        var ownerItems = owner.GetRequiredService<ItemService>();
        var paint = await ownerItems.CaptureAsync("Paint the shed", project.Id, token);
        var roof = await ownerItems.CaptureAsync("Mend the roof", project.Id, token);
        var ownersOwn = await ownerItems.CaptureAsync("The owner's own", token);
        var sand = (await owner.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "Sand the door", token))!;
        var coat = (await owner.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "First coat", token))!;
        var membersOwn = await member.GetRequiredService<ItemService>().CaptureAsync("The member's own", token);
        var memberSubtasks = member.GetRequiredService<SubtaskService>();
        var moved = role == ProjectRole.Editor ? SubtaskMove.Moved : SubtaskMove.Unavailable;

        (await memberSubtasks.MoveUnderAsync(sand.Id, roof.Id, null, token)).Should().Be(moved);
        (await memberSubtasks.MakeItemAsync(coat.Id, token)).Should().Be(role == ProjectRole.Editor ? ChangeOutcome.Saved : ChangeOutcome.Unavailable);

        // An item stays its owner's: the member's own goes under none of the owner's, nor the other way, and
        // nothing of the project goes under an item the member does not see.
        (await memberSubtasks.MoveUnderAsync(membersOwn.Id, paint.Id, null, token)).Should().Be(SubtaskMove.Unavailable);
        (await memberSubtasks.MoveUnderAsync(sand.Id, membersOwn.Id, null, token)).Should().Be(SubtaskMove.Unavailable);
        (await memberSubtasks.MoveUnderAsync(sand.Id, ownersOwn.Id, null, token)).Should().Be(SubtaskMove.Unavailable);
        (await member.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().ContainSingle(item => item.Id == membersOwn.Id);
        (await owner.GetRequiredService<ItemQueries>().GetProjectItemsAsync(project.Id, token)).Should().HaveCount(role == ProjectRole.Editor ? 3 : 2);
    }

    [Fact]
    public async Task ALabelPutOnAnItem_JustBeforeItIsMadeASubtask_IsSeen_AndTheMoveRefused()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var items = services.GetRequiredService<ItemService>();
        var shed = await services.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        var later = await services.GetRequiredService<LabelService>().CreateAsync(shed.Id, "later", Colour.Slate, token);
        var paint = await items.CaptureAsync("Paint the shed", shed.Id, token);
        var sand = await items.CaptureAsync("Sand the door", shed.Id, token);

        // The label goes on between the move's read and its write, which finds the item written and reads again.
        var otherWindow = new BeforeCommand(BeforeCommand.IsItemUpdate, () => services.GetRequiredService<ItemPlacementService>().SetLabelAsync(sand.Id, later.Id, true, token));
        await using var moving = database.CreateServicesFor(user, otherWindow);

        (await moving.GetRequiredService<SubtaskService>().MoveUnderAsync(sand.Id, paint.Id, null, token)).Should().Be(SubtaskMove.HasLabels);

        otherWindow.Matches.Should().Be(1);
        (await services.GetRequiredService<ItemQueries>().GetProjectItemsAsync(shed.Id, token)).Should().Contain(item => item.Id == sand.Id && item.Labels.Count == 1);
    }

    [Fact]
    public async Task TwoMovesThatMeet_LeaveNoSubtaskUnderASubtask()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var items = services.GetRequiredService<ItemService>();
        var subtasks = services.GetRequiredService<SubtaskService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var shed = await items.CaptureAsync("The shed", token);
        var paint = await items.CaptureAsync("Paint the shed", token);
        var sand = await items.CaptureAsync("Sand the door", token);

        // While "Sand" goes under "Paint", "Paint" itself goes under "The shed": the second is stored first, and
        // the database's key refuses the first, which would hang a subtask on a subtask.
        var otherWindow = new BeforeCommand(BeforeCommand.IsItemUpdate, () => subtasks.MoveUnderAsync(paint.Id, shed.Id, null, token));
        await using var moving = database.CreateServicesFor(user, otherWindow);

        (await moving.GetRequiredService<SubtaskService>().MoveUnderAsync(sand.Id, paint.Id, null, token)).Should().Be(SubtaskMove.Unavailable);

        (await queries.GetAsync(shed.Id, token))!.Subtasks.Should().ContainSingle(subtask => subtask.Id == paint.Id);
        (await queries.GetInboxAsync(token)).Select(item => item.Id).Should().BeEquivalentTo([shed.Id, sand.Id]);
        (await queries.GetAsync(sand.Id, token))!.Subtasks.Should().BeEmpty();
    }
}