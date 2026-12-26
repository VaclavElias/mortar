namespace Mortar.Tests.Services;

/// <summary>
/// Where an item is and the labels it carries there, when two changes meet. Both are made, the later one to what
/// is stored by then: an item or a label given twice is there once, an item is never left in no project, and a
/// label never goes without the places it is on. A second change is put between the read and the write of the
/// first with <see cref="BeforeCommand"/>; one that has to wait for the first is started there and awaited after it.
/// </summary>
public class ItemPlacementTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTimeOffset _moment = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task AnItemTakenOutOfItsLastTwoProjectsAtTheSameMoment_IsInItsOwnersInboxOnce()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var (signedIn, member) = await database.CreateServicesForNewUserAsync(token);
        await signedIn.DisposeAsync();
        await database.AddMemberAsync(home.GardenId, member.Id, ProjectRole.Editor, token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        await home.Placements.SetInProjectAsync(item.Id, home.GardenId, true, token);

        // Both have the same clock, which stands still: a second write to the item is told from the first by the
        // row's version and not by its time. The member sees the garden alone, and the house counts all the same.
        var clock = new StandingClock(_moment);
        await using var owner = database.CreateServicesFor(home.User, clock);
        ChangeOutcome? owners = null;
        var ownersChange = new BeforeCommand(BeforeCommand.IsItemUpdate, async () => owners = await owner.GetRequiredService<ItemPlacementService>().SetInProjectAsync(item.Id, home.HouseId, false, token));
        await using var members = database.CreateServicesFor(member, clock, ownersChange);

        var outcome = await members.GetRequiredService<ItemPlacementService>().SetInProjectAsync(item.Id, home.GardenId, false, token);

        owners.Should().Be(ChangeOutcome.Saved);
        outcome.Should().Be(ChangeOutcome.Saved);
        ownersChange.Matches.Should().Be(2, "the member's first write found the item changed, and its places were read again");
        (await PlacesAsync(item.Id, token)).Should().Equal(home.InboxId);
    }

    [Fact]
    public async Task AnItemAddedToAProject_WhileItIsTakenOutOfItsLast_IsInThatProjectAlone()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);

        // The other window sends the item to the inbox after this one read it in the house.
        var otherWindow = new BeforeCommand(BeforeCommand.IsItemUpdate, () => home.Placements.SetInProjectAsync(item.Id, home.HouseId, false, token));
        await using var adding = database.CreateServicesFor(home.User, otherWindow);

        var outcome = await adding.GetRequiredService<ItemPlacementService>().SetInProjectAsync(item.Id, home.GardenId, true, token);

        outcome.Should().Be(ChangeOutcome.Saved);
        (await PlacesAsync(item.Id, token)).Should().Equal([home.GardenId], "the inbox holds no item that another project holds");
    }

    [Fact]
    public async Task AnItemWrittenSinceItWasRead_IsReadAgain_AndTheOthersOfTheSameChangeAreNotHeldBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var paint = await home.Items.CaptureAsync("Order the paint", token);
        var brushes = await home.Items.CaptureAsync("Buy brushes", token);
        var tick = new BeforeCommand(BeforeCommand.IsItemUpdate, () => home.Items.SetDoneAsync(paint.Id, true, token));
        await using var adding = database.CreateServicesFor(home.User, tick);

        var result = await adding.GetRequiredService<ItemPlacementService>().AddToProjectAsync([paint.Id, brushes.Id], home.HouseId, token);

        result.Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 2));
        tick.Matches.Should().Be(3, "the paint's write was refused once, and made after the brushes'");
        (await PlacesAsync(paint.Id, token)).Should().Equal(home.HouseId);
        (await PlacesAsync(brushes.Id, token)).Should().Equal(home.HouseId);
        (await home.Queries.GetAsync(paint.Id, token))!.IsDone.Should().BeTrue("the tick that came between is kept");
    }

    [Fact]
    public async Task AnItemAddedToTheSameProjectTwiceAtTheSameMoment_IsThereOnce_AndTheSecondChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", token);
        var second = Task.FromResult(ChangeOutcome.Unavailable);
        var waited = false;

        // Whoever adds an item to a project holds the project until the item is there, so the second addition
        // waits for the first: it is started here and awaited afterwards.
        var otherWindow = new BeforeCommand(BeforeCommand.IsItemUpdate, async () =>
        {
            second = home.Placements.SetInProjectAsync(item.Id, home.HouseId, true, token);
            await database.WaitUntilBlockedAsync(second, token);
            waited = !second.IsCompleted;
        });
        await using var first = database.CreateServicesFor(home.User, otherWindow);

        var outcome = await first.GetRequiredService<ItemPlacementService>().SetInProjectAsync(item.Id, home.HouseId, true, token);

        outcome.Should().Be(ChangeOutcome.Saved);
        (await second).Should().Be(ChangeOutcome.Unchanged);
        waited.Should().BeTrue("two additions to one project go one after the other");
        (await PlacesAsync(item.Id, token)).Should().Equal(home.HouseId);
    }

    [Fact]
    public async Task AProjectDeleted_WhileAnItemIsCapturedInIt_WaitsForTheItem_AndSendsItToTheInbox()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var deletion = Task.CompletedTask;
        var waited = false;

        // The capture has read the project and is about to add the item when the deletion starts. The deletion
        // cannot go on until the item is stored, so it is started here and awaited afterwards.
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("Items"), async () =>
        {
            deletion = home.Projects.DeleteAsync(home.HouseId, token);
            await database.WaitUntilBlockedAsync(deletion, token);
            waited = !deletion.IsCompleted;
        });
        await using var capturing = database.CreateServicesFor(home.User, otherWindow);

        var captured = await capturing.GetRequiredService<ItemService>().CaptureAsync("Order the paint", home.HouseId, token);
        await deletion;

        waited.Should().BeTrue("a project is not deleted while an item is added to it");
        captured.Projects.Should().ContainSingle().Which.Id.Should().Be(home.HouseId);
        (await home.Projects.GetAsync(home.HouseId, token)).Should().BeNull();
        (await PlacesAsync(captured.Id, token)).Should().Equal(home.InboxId);
    }

    [Fact]
    public async Task AProjectDeleted_WhileAnItemIsAddedToIt_WaitsForTheItem_AndSendsItBackToTheInbox()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var post = await home.Items.CaptureAsync("Sort the post", token);
        var deletion = Task.CompletedTask;
        var waited = false;
        var otherWindow = new BeforeCommand(BeforeCommand.IsItemUpdate, async () =>
        {
            deletion = home.Projects.DeleteAsync(home.HouseId, token);
            await database.WaitUntilBlockedAsync(deletion, token);
            waited = !deletion.IsCompleted;
        });
        await using var adding = database.CreateServicesFor(home.User, otherWindow);

        var outcome = await adding.GetRequiredService<ItemPlacementService>().SetInProjectAsync(post.Id, home.HouseId, true, token);
        await deletion;

        outcome.Should().Be(ChangeOutcome.Saved);
        waited.Should().BeTrue("a project is not deleted while an item is added to it");
        (await home.Projects.GetAsync(home.HouseId, token)).Should().BeNull();
        (await PlacesAsync(post.Id, token)).Should().Equal(home.InboxId);
    }

    [Fact]
    public async Task AnItemCapturedInAProject_WhileItIsDeleted_WaitsForTheDeletion_AndIsRefused()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var fence = await home.Items.CaptureAsync("Paint the fence", home.HouseId, token);
        var capture = Task.FromResult(fence);
        var waited = false;

        // The deletion has seen to the project's items and is about to delete it when the capture starts.
        var otherWindow = new BeforeCommand(BeforeCommand.DeletesFrom("Projects"), async () =>
        {
            capture = home.Items.CaptureAsync("Order the paint", home.HouseId, token);
            await database.WaitUntilBlockedAsync(capture, token);
            waited = !capture.IsCompleted;
        });
        await using var deleting = database.CreateServicesFor(home.User, otherWindow);

        await deleting.GetRequiredService<ProjectService>().DeleteAsync(home.HouseId, token);
        var refused = () => capture;

        await refused.Should().ThrowAsync<InvalidOperationException>().WithMessage("The project to add the item to is gone*");
        waited.Should().BeTrue("an item is not added to a project while it is deleted");
        (await PlacesAsync(fence.Id, token)).Should().Equal(home.InboxId);
        (await ItemsInNoProjectAsync(home.User.Id, token)).Should().Be(0);
    }

    [Fact]
    public async Task AnItemAddedToAProject_WhileItIsDeleted_WaitsForTheDeletion_AndStaysWhereItWas()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var post = await home.Items.CaptureAsync("Sort the post", token);
        var addition = Task.FromResult(ChangeOutcome.Saved);
        var waited = false;
        var otherWindow = new BeforeCommand(BeforeCommand.DeletesFrom("Projects"), async () =>
        {
            addition = home.Placements.SetInProjectAsync(post.Id, home.HouseId, true, token);
            await database.WaitUntilBlockedAsync(addition, token);
            waited = !addition.IsCompleted;
        });
        await using var deleting = database.CreateServicesFor(home.User, otherWindow);

        await deleting.GetRequiredService<ProjectService>().DeleteAsync(home.HouseId, token);

        (await addition).Should().Be(ChangeOutcome.Unavailable);
        waited.Should().BeTrue("an item is not added to a project while it is deleted");
        (await PlacesAsync(post.Id, token)).Should().Equal(home.InboxId);
    }

    [Fact]
    public async Task AnItemTakenOutOfItsOtherProject_WhileAProjectThatHoldsItIsDeleted_WaitsForTheDeletion_AndGoesToTheInbox()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        await home.Placements.SetInProjectAsync(item.Id, home.GardenId, true, token);
        var removal = Task.FromResult(ChangeOutcome.Unavailable);
        var waited = false;

        // The deletion of the house has seen that the garden holds the item too, and is about to delete the house
        // when the item is taken out of the garden. It wrote the item first, so the removal waits and then reads
        // that the garden alone holds the item.
        var otherWindow = new BeforeCommand(BeforeCommand.DeletesFrom("Projects"), async () =>
        {
            removal = home.Placements.SetInProjectAsync(item.Id, home.GardenId, false, token);
            await database.WaitUntilBlockedAsync(removal, token);
            waited = !removal.IsCompleted;
        });
        await using var deleting = database.CreateServicesFor(home.User, otherWindow);

        await deleting.GetRequiredService<ProjectService>().DeleteAsync(home.HouseId, token);

        (await removal).Should().Be(ChangeOutcome.Saved);
        waited.Should().BeTrue("an item's places are not changed while a project that holds it is deleted");
        (await PlacesAsync(item.Id, token)).Should().Equal(home.InboxId);
    }

    [Fact]
    public async Task ALabelPutOnAnItemTwiceAtTheSameMoment_IsOnItOnce_AndTheSecondChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        var today = await home.Labels.CreateAsync(home.HouseId, "today", Colour.Ivy, token);

        // The other window's label goes on after this one saw none and before its own is sent.
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("ItemProjectLabels"), () => home.Placements.SetLabelAsync(item.Id, today.Id, true, token));
        await using var labelling = database.CreateServicesFor(home.User, otherWindow);
        var announced = new List<DataChange>();
        labelling.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        var outcome = await labelling.GetRequiredService<ItemPlacementService>().SetLabelAsync(item.Id, today.Id, true, token);

        outcome.Should().Be(ChangeOutcome.Unchanged);
        otherWindow.Matches.Should().Be(1, "this window had seen no label before the other one put it on");
        announced.Should().BeEmpty("the label is the other window's, which said so itself");
        (await LabelsOnAsync(item.Id, token)).Should().Equal(today.Id);
    }

    [Fact]
    public async Task ALabelTakenOffTwiceAtTheSameMoment_IsOff_AndTheSecondChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        var today = await home.Labels.CreateAsync(home.HouseId, "today", Colour.Ivy, token);
        await home.Placements.SetLabelAsync(item.Id, today.Id, true, token);
        var otherWindow = new BeforeCommand(BeforeCommand.DeletesFrom("ItemProjectLabels"), () => home.Placements.SetLabelAsync(item.Id, today.Id, false, token));
        await using var labelling = database.CreateServicesFor(home.User, otherWindow);

        var outcome = await labelling.GetRequiredService<ItemPlacementService>().SetLabelAsync(item.Id, today.Id, false, token);

        outcome.Should().Be(ChangeOutcome.Unchanged);
        otherWindow.Matches.Should().Be(1);
        (await LabelsOnAsync(item.Id, token)).Should().BeEmpty();
    }

    [Fact]
    public async Task ALabelDraggedOntoTwoItemsAtTheSameMoment_IsMadeOnce_AndIsOnBoth()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var paint = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        var brushes = await home.Items.CaptureAsync("Buy brushes", home.HouseId, token);

        // Neither window finds a label of that name in the project, and both set out to make it.
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("Labels"), () => home.Placements.AddLabelByNameAsync(brushes.Id, "today", Colour.Ivy, home.HouseId, token));
        await using var dragging = database.CreateServicesFor(home.User, otherWindow);

        var outcome = await dragging.GetRequiredService<ItemPlacementService>().AddLabelByNameAsync(paint.Id, "today", Colour.Sky, home.HouseId, token);

        var made = (await home.Labels.GetLabelsAsync(token)).Where(label => label.ProjectId == home.HouseId && label.Name == "today").ToList();

        outcome.Should().Be(ChangeOutcome.Saved);
        otherWindow.Matches.Should().Be(1, "the second time the label was there, and was not made again");
        made.Should().ContainSingle().Which.Colour.Should().Be(Colour.Ivy, "the label is the one that was made first");
        (await LabelsOnAsync(paint.Id, token)).Should().Equal(made[0].Id);
        (await LabelsOnAsync(brushes.Id, token)).Should().Equal(made[0].Id);
    }

    [Fact]
    public async Task ALabelDeleted_WhileItIsPutOnAnItem_IsTakenOffThatItemToo()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        var today = await home.Labels.CreateAsync(home.HouseId, "today", Colour.Ivy, token);

        // The deletion has taken the label off every item and is about to delete it when another window puts it on one.
        var otherWindow = new BeforeCommand(BeforeCommand.DeletesFrom("Labels"), () => home.Placements.SetLabelAsync(item.Id, today.Id, true, token));
        await using var deleting = database.CreateServicesFor(home.User, otherWindow);

        await deleting.GetRequiredService<LabelService>().DeleteAsync(today.Id, token);

        otherWindow.Matches.Should().Be(2, "the database refused to delete a label that was on an item, and the label was taken off and deleted again");
        (await home.Labels.GetLabelsAsync(token)).Should().NotContain(label => label.Id == today.Id);
        (await LabelsOnAsync(item.Id, token)).Should().BeEmpty();
        (await PlacesAsync(item.Id, token)).Should().Equal(home.HouseId);
    }

    [Fact]
    public async Task ALabelPutOnAnItem_WhileItIsDeleted_IsNotPutOn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        var today = await home.Labels.CreateAsync(home.HouseId, "today", Colour.Ivy, token);
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("ItemProjectLabels"), () => home.Labels.DeleteAsync(today.Id, token));
        await using var labelling = database.CreateServicesFor(home.User, otherWindow);
        var announced = new List<DataChange>();
        labelling.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        var outcome = await labelling.GetRequiredService<ItemPlacementService>().SetLabelAsync(item.Id, today.Id, true, token);

        outcome.Should().Be(ChangeOutcome.Unavailable);
        announced.Should().BeEmpty();
        (await home.Labels.GetLabelsAsync(token)).Should().NotContain(label => label.Id == today.Id);
        (await LabelsOnAsync(item.Id, token)).Should().BeEmpty();
    }

    [Fact]
    public async Task ALabelPutOnAnItem_WhileTheItemLeavesTheLabelsProject_IsNotPutOn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var home = await SetUpAsync(token);
        var item = await home.Items.CaptureAsync("Order the paint", home.HouseId, token);
        var today = await home.Labels.CreateAsync(home.HouseId, "today", Colour.Ivy, token);
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("ItemProjectLabels"), () => home.Placements.SetInProjectAsync(item.Id, home.HouseId, false, token));
        await using var labelling = database.CreateServicesFor(home.User, otherWindow);

        var outcome = await labelling.GetRequiredService<ItemPlacementService>().SetLabelAsync(item.Id, today.Id, true, token);

        outcome.Should().Be(ChangeOutcome.Unavailable);
        (await PlacesAsync(item.Id, token)).Should().Equal(home.InboxId);
        (await LabelsOnAsync(item.Id, token)).Should().BeEmpty("a label is on an item only where the label's project holds it");
    }

    // A user with two projects, signed in.
    private async Task<Home> SetUpAsync(CancellationToken token)
    {
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var garden = await projectService.CreateAsync("Garden", token);

        await using var context = database.CreateContext();

        var inboxId = await context.Projects.Where(project => project.OwnerId == user.Id && project.IsInbox).Select(project => project.Id).SingleAsync(token);

        return new Home(services, user, house.Id, garden.Id, inboxId);
    }

    // The projects that hold an item, whoever sees them, lowest id first.
    private async Task<List<int>> PlacesAsync(int itemId, CancellationToken token)
    {
        await using var context = database.CreateContext();

        return await context.ItemProjects.Where(placement => placement.ItemId == itemId).OrderBy(placement => placement.ProjectId).Select(placement => placement.ProjectId).ToListAsync(token);
    }

    // The labels on an item, in whichever of its projects.
    private async Task<List<int>> LabelsOnAsync(int itemId, CancellationToken token)
    {
        await using var context = database.CreateContext();

        return await context.ItemProjectLabels.Where(use => use.ItemId == itemId).OrderBy(use => use.LabelId).Select(use => use.LabelId).ToListAsync(token);
    }

    // How many of a user's items no project holds, which is none while the rules are kept.
    private async Task<int> ItemsInNoProjectAsync(int userId, CancellationToken token)
    {
        await using var context = database.CreateContext();

        return await context.Items.CountAsync(item => item.OwnerId == userId && item.Placements.Count == 0, token);
    }

    private sealed record Home(ServiceProvider Services, User User, int HouseId, int GardenId, int InboxId) : IAsyncDisposable
    {
        public ItemService Items => Services.GetRequiredService<ItemService>();

        public ItemPlacementService Placements => Services.GetRequiredService<ItemPlacementService>();

        public ItemQueries Queries => Services.GetRequiredService<ItemQueries>();

        public ProjectService Projects => Services.GetRequiredService<ProjectService>();

        public LabelService Labels => Services.GetRequiredService<LabelService>();

        public ValueTask DisposeAsync() => Services.DisposeAsync();
    }
}