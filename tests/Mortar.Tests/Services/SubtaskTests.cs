namespace Mortar.Tests.Services;

/// <summary>
/// A subtask is an item with a parent: it shows under its parent and nowhere else, is seen and changed by
/// whoever sees and changes the parent, and goes with it.
/// </summary>
public class SubtaskTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ASubtask_ShowsUnderItsItem_InTheOrderItWasAdded_AndNowhereByItself()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var subtasks = services.GetRequiredService<SubtaskService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        var paint = await services.GetRequiredService<ItemService>().CaptureAsync("Paint the shed", project.Id, token);
        var announced = new List<ChangeNotice>();
        services.GetRequiredService<ChangeNotifier>().Changed += announced.Add;

        var sand = (await subtasks.AddAsync(paint.Id, "  Sand the door  ", token))!;
        var coat = (await subtasks.AddAsync(paint.Id, "First coat", token))!;

        sand.Should().Be(new Subtask(sand.Id, "Sand the door", false));
        announced.Should().HaveCount(2).And.OnlyContain(notice => notice.Kind == DataChange.Items && notice.ItemIds.Contains(paint.Id));

        var listed = (await queries.GetProjectItemsAsync(project.Id, token)).Should().ContainSingle().Subject;
        listed.Subtasks.Should().Equal(sand, coat);
        listed.DoneSubtasks.Should().Be(0);
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().Equal(sand, coat);

        // Neither a list nor a count takes a subtask for an item, and a search finds the item it is under.
        (await queries.GetInboxAsync(token)).Should().BeEmpty();
        (await queries.GetMatchingAsync("door", token)).Should().ContainSingle(item => item.Id == paint.Id, "a word of a subtask finds its item");
        (await queries.GetMatchingAsync("shed", token)).Should().ContainSingle(item => item.Id == paint.Id);
        (await queries.GetOpenCountsAsync(token)).Should().BeEquivalentTo(new { Inbox = 0, Starred = 0, Archived = 0 });
        (await queries.GetOpenCountsAsync(token)).ByProject[project.Id].Should().Be(1);

        var board = await services.GetRequiredService<BoardQueries>().GetAsync(null, token);
        board.ItemsOn(board.Cards.Single(card => card.ProjectId == project.Id)).Should().ContainSingle().Which.Subtasks.Should().Equal(sand, coat);
        (await services.GetRequiredService<ItemTransferService>().GetCsvAsync(token)).Should().Contain("Paint the shed").And.NotContain("Sand the door");
    }

    [Fact]
    public async Task ASubtask_IsTickedAndRenamed_AsAnItemIs()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var items = services.GetRequiredService<ItemService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var paint = await items.CaptureAsync("Paint the shed", token);
        var sand = (await services.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "Sand the door", token))!;

        (await items.SetDoneAsync(sand.Id, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.Saved, sand.Id, true));
        (await items.SaveTextAsync(new ItemTextEdit(sand.Id, new TextEdit("Sand the door", "Sand the frame"), new TextEdit("", "")), token)).Outcome.Should().Be(ChangeOutcome.Saved);

        var listed = (await queries.GetInboxAsync(token)).Should().ContainSingle().Subject;
        listed.Subtasks.Should().Equal(new Subtask(sand.Id, "Sand the frame", true));
        listed.DoneSubtasks.Should().Be(1);
        listed.IsDone.Should().BeFalse("a subtask's tick is its own");

        // The item is done while a subtask is open, and keeps its subtasks.
        var coat = (await services.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "First coat", token))!;
        await items.SetDoneAsync(paint.Id, true, token);

        (await queries.GetInboxAsync(token)).Should().ContainSingle().Which.Should().Match<ItemSummary>(item => item.IsDone && item.Subtasks.Count == 2 && !item.Subtasks[1].IsDone && item.Subtasks[1].Id == coat.Id);
    }

    [Fact]
    public async Task ASubtask_HasNoSubtasks_AndNoPlaceOfItsOwn()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var subtasks = services.GetRequiredService<SubtaskService>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        var paint = await services.GetRequiredService<ItemService>().CaptureAsync("Paint the shed", token);
        var sand = (await subtasks.AddAsync(paint.Id, "Sand the door", token))!;

        (await subtasks.AddAsync(sand.Id, "Find the sandpaper", token)).Should().BeNull();
        (await subtasks.AddAsync(int.MaxValue, "Of nothing", token)).Should().BeNull();
        (await services.GetRequiredService<ItemPlacementService>().SetInProjectAsync(sand.Id, project.Id, true, token)).Should().Be(ChangeOutcome.Unavailable);

        await using var context = database.CreateContext();

        (await context.ItemProjects.CountAsync(placement => placement.ItemId == sand.Id, token)).Should().Be(0);

        // The database holds a subtask to a parent that is no subtask and has the same owner, whoever writes the row.
        var now = DateTime.UtcNow;
        context.Items.Add(new Item { OwnerId = user.Id, CreatedById = user.Id, ParentId = sand.Id, Title = "Under a subtask", CreatedAt = now, UpdatedAt = now });

        (await context.Invoking(context => context.SaveChangesAsync(token)).Should().ThrowAsync<DbUpdateException>()).WithInnerException<Microsoft.Data.SqlClient.SqlException>().Which.Message.Should().Contain("FK_Items_Items_Parent");

        await using var other = database.CreateContext();
        var (strangerServices, stranger) = await database.CreateServicesForNewUserAsync(token);
        await using var strangerDisposal = strangerServices;
        other.Items.Add(new Item { OwnerId = stranger.Id, CreatedById = stranger.Id, ParentId = paint.Id, Title = "Under another's item", CreatedAt = now, UpdatedAt = now });

        (await other.Invoking(context => context.SaveChangesAsync(token)).Should().ThrowAsync<DbUpdateException>()).WithInnerException<Microsoft.Data.SqlClient.SqlException>().Which.Message.Should().Contain("FK_Items_Items_Parent");
    }

    [Fact]
    public async Task ASubtask_GoesWithItsItem_AndAloneWhenItIsDeleted()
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
        var felt = (await subtasks.AddAsync(roof.Id, "Order the felt", token))!;

        // Only a subtask is deleted here: an item of its own stays.
        (await subtasks.DeleteAsync(roof.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await subtasks.DeleteAsync(sand.Id, token)).Should().Be(ChangeOutcome.Saved);
        (await subtasks.DeleteAsync(sand.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await queries.GetAsync(paint.Id, token))!.Subtasks.Should().Equal(coat);

        (await items.DeleteAsync([paint.Id, roof.Id], token)).Should().Be(ItemsChangeResult.Of(2, 0));

        await using var context = database.CreateContext();

        (await context.Items.CountAsync(item => item.Id == coat.Id || item.Id == felt.Id || item.Id == paint.Id || item.Id == roof.Id, token)).Should().Be(0);
    }

    [Fact]
    public async Task ASubtask_StaysWithItsItem_WhenTheProjectOrTheAccountsDataIsDeleted()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var items = services.GetRequiredService<ItemService>();
        var queries = services.GetRequiredService<ItemQueries>();
        var projects = services.GetRequiredService<ProjectService>();
        var project = await projects.CreateAsync("Shed", token);
        var paint = await items.CaptureAsync("Paint the shed", project.Id, token);
        var sand = (await services.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "Sand the door", token))!;

        await projects.DeleteAsync(project.Id, token);

        // The item went back to the inbox, and its subtask neither went there by itself nor was lost.
        (await queries.GetInboxAsync(token)).Should().ContainSingle().Which.Subtasks.Should().Equal(sand);

        await items.SetArchivedAsync(paint.Id, true, token);

        (await queries.GetArchiveAsync(token)).Should().ContainSingle().Which.Subtasks.Should().Equal(sand);
        (await queries.GetOpenCountsAsync(token)).Archived.Should().Be(1);

        await services.GetRequiredService<AccountService>().DeleteDataAsync(token);

        (await queries.GetArchiveAsync(token)).Should().BeEmpty();

        await using var context = database.CreateContext();

        (await context.Items.CountAsync(item => item.Id == sand.Id || item.Id == paint.Id, token)).Should().Be(0);
    }

    [Theory]
    [InlineData(ProjectRole.Viewer)]
    [InlineData(ProjectRole.Editor)]
    public async Task AMember_SeesTheSubtasksOfASharedItem_AndChangesThemAsAnEditorAlone(ProjectRole role)
    {
        var token = TestContext.Current.CancellationToken;
        await using var owner = await database.SignInNewUserAsync(token);
        var (member, memberUser) = await database.CreateServicesForNewUserAsync(token);
        await using var memberDisposal = member;
        await using var stranger = await database.SignInNewUserAsync(token);
        var project = await owner.GetRequiredService<ProjectService>().CreateAsync("Shed", token);
        await database.AddMemberAsync(project.Id, memberUser.Id, role, token);
        var paint = await owner.GetRequiredService<ItemService>().CaptureAsync("Paint the shed", project.Id, token);
        var privateItem = await owner.GetRequiredService<ItemService>().CaptureAsync("The owner's own", token);
        var sand = (await owner.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "Sand the door", token))!;
        var secret = (await owner.GetRequiredService<SubtaskService>().AddAsync(privateItem.Id, "Nobody else's", token))!;
        var canChange = role == ProjectRole.Editor;
        var memberItems = member.GetRequiredService<ItemService>();
        var memberSubtasks = member.GetRequiredService<SubtaskService>();

        var listed = (await member.GetRequiredService<ItemQueries>().GetProjectItemsAsync(project.Id, token)).Should().ContainSingle().Subject;
        var board = await member.GetRequiredService<BoardQueries>().GetAsync(null, token);

        listed.Subtasks.Should().Equal(sand);
        listed.CanChange.Should().Be(canChange);
        board.Find(paint.Id)!.Subtasks.Should().Equal(sand);

        var added = await memberSubtasks.AddAsync(paint.Id, "First coat", token);
        var ticked = await memberItems.SetDoneAsync(sand.Id, true, token);
        var renamed = await memberItems.SaveTextAsync(new ItemTextEdit(sand.Id, new TextEdit("Sand the door", "Sand the frame"), new TextEdit("", "")), token);

        (added is not null).Should().Be(canChange);
        ticked.Outcome.Should().Be(canChange ? ChangeOutcome.Saved : ChangeOutcome.Unavailable);
        renamed.Outcome.Should().Be(canChange ? ChangeOutcome.Saved : ChangeOutcome.Unavailable);
        (await memberSubtasks.DeleteAsync(sand.Id, token)).Should().Be(canChange ? ChangeOutcome.Saved : ChangeOutcome.Unavailable);

        // What a member adds is the owner's, as an item is.
        if (added is not null)
        {
            await using var context = database.CreateContext();

            (await context.Items.SingleAsync(item => item.Id == added.Id, token)).Should().Match<Item>(item => item.OwnerId != memberUser.Id && item.CreatedById == memberUser.Id);
        }

        // A subtask of an item the member does not see is nobody else's, and a stranger reaches none.
        (await memberItems.SetDoneAsync(secret.Id, true, token)).Outcome.Should().Be(ChangeOutcome.Unavailable);
        (await memberSubtasks.AddAsync(privateItem.Id, "Pushed in", token)).Should().BeNull();
        (await memberSubtasks.DeleteAsync(secret.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await stranger.GetRequiredService<SubtaskService>().AddAsync(paint.Id, "Pushed in", token)).Should().BeNull();
        (await stranger.GetRequiredService<ItemService>().SetDoneAsync(secret.Id, true, token)).Outcome.Should().Be(ChangeOutcome.Unavailable);
        (await stranger.GetRequiredService<ItemQueries>().GetAsync(secret.Id, token)).Should().BeNull();
        (await owner.GetRequiredService<ItemQueries>().GetAsync(privateItem.Id, token))!.Subtasks.Should().Equal(secret);
    }
}