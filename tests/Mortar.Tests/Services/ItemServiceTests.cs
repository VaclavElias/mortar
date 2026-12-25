namespace Mortar.Tests.Services;

public class ItemServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ACapturedItem_LandsInTheInbox_WithItsTitleTrimmed()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var _ = services;
        var itemService = services.GetRequiredService<ItemService>();
        var timesRaised = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => timesRaised += change == DataChange.ItemCaptured ? 1 : 0;

        var captured = await itemService.CaptureAsync("  Renew the car insurance  ", token);

        timesRaised.Should().Be(1);

        await using var context = database.CreateContext();
        var stored = await context.Items.Include(item => item.Projects).SingleAsync(item => item.Id == captured.Id, token);

        stored.Title.Should().Be("Renew the car insurance");
        stored.OwnerId.Should().Be(user.Id);
        stored.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.Projects.Should().ContainSingle().Which.IsInbox.Should().BeTrue();
        (await itemService.GetInboxAsync(token)).Should().ContainSingle(item => item.Id == captured.Id);
    }

    [Fact]
    public async Task EveryChangeToAnItem_IsAnnounced_SoWhatCountsItemsCountsAgain()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var label = await services.GetRequiredService<LabelService>().CreateAsync(project.Id, "later", Colour.Slate, token);
        var item = await itemService.CaptureAsync("Renew the car insurance", token);
        var announced = new List<DataChange>();
        services.GetRequiredService<ChangeNotifier>().Changed += announced.Add;

        await itemService.RewriteAsync(item, "Renew the insurance", "Notes", token);
        await itemService.SetDoneAsync(item.Id, true, token);
        await itemService.SetStarredAsync(item.Id, true, token);
        await itemService.SetStarredAsync(item.Id, false, token);
        await itemService.SetArchivedAsync([item.Id], true, token);
        await itemService.SetInProjectAsync(item.Id, project.Id, true, token);
        await itemService.SetLabelAsync(item.Id, label.Id, true, token);
        await itemService.AddLabelByNameAsync(item.Id, "soon", Colour.Sky, project.Id, token);
        await itemService.SetInProjectAsync(item.Id, project.Id, false, token);

        announced.Should().HaveCount(9).And.OnlyContain(change => change == DataChange.Items);

        // An item that is not there changes nothing, and a second star is no change either.
        await itemService.SetStarredAsync(item.Id, true, token);
        announced.Clear();

        await itemService.SetStarredAsync(item.Id, true, token);
        await itemService.SetInProjectAsync(int.MaxValue, project.Id, true, token);
        await itemService.SetLabelAsync(int.MaxValue, label.Id, true, token);

        announced.Should().BeEmpty();
    }

    [Fact]
    public async Task AStarGivenTwiceAtTheSameMoment_IsOneStar_AndNoError()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var _ = services;
        var itemService = services.GetRequiredService<ItemService>();
        var item = await itemService.CaptureAsync("Renew the car insurance", token);

        // The other window's star goes in after this one saw none and before its own is sent.
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("ItemStars"), () => itemService.SetStarredAsync(item.Id, true, token));
        await using var starring = database.CreateServicesFor(user, otherWindow);
        var announced = new List<DataChange>();
        starring.GetRequiredService<ChangeNotifier>().Changed += announced.Add;

        await starring.GetRequiredService<ItemService>().SetStarredAsync(item.Id, true, token);

        otherWindow.Matches.Should().Be(1, "this window had seen no star before the other one gave it");
        announced.Should().BeEmpty("the star is the other window's, which said so itself");
        (await itemService.GetStarredAsync(token)).Should().ContainSingle(starred => starred.Id == item.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyTitle_IsRefused(string title)
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);

        var act = () => services.GetRequiredService<ItemService>().CaptureAsync(title, token);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ATitleThatIsTooLong_IsRefused()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);

        var act = () => services.GetRequiredService<ItemService>().CaptureAsync(new string('a', 501), token);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task TheInbox_ListsNewestFirst()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();

        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);

        var inbox = await itemService.GetInboxAsync(token);

        inbox.Select(item => item.Id).Should().Equal(second.Id, first.Id);
    }

    [Fact]
    public async Task DoneItems_AreListedBelowTheOpenOnes()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var third = await itemService.CaptureAsync("Third", token);
        await itemService.SetDoneAsync(third.Id, true, token);
        await itemService.SetDoneAsync(second.Id, true, token);

        var inbox = await itemService.GetInboxAsync(token);

        inbox.Select(item => item.Id).Should().Equal(first.Id, third.Id, second.Id);
    }

    [Fact]
    public async Task DoneAndStarred_AreStored_AndStarredItemsAreListed()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var plain = await itemService.CaptureAsync("Plain", token);
        var starred = await itemService.CaptureAsync("Starred", token);

        await itemService.SetStarredAsync(starred.Id, true, token);
        await itemService.SetDoneAsync(starred.Id, true, token);

        var listed = (await itemService.GetStarredAsync(token)).Should().ContainSingle().Subject;
        listed.Id.Should().Be(starred.Id);
        listed.IsDone.Should().BeTrue();
        listed.UpdatedAt.Should().BeOnOrAfter(listed.CreatedAt);
        (await itemService.GetInboxAsync(token)).Should().Contain(item => item.Id == plain.Id && !item.IsStarred && !item.IsDone);

        await itemService.SetStarredAsync(starred.Id, false, token);

        (await itemService.GetStarredAsync(token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AnArchivedItem_LeavesTheInboxAndTheStarredList_AndComesBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var item = await itemService.CaptureAsync("Old news", token);
        await itemService.SetStarredAsync(item.Id, true, token);

        await itemService.SetArchivedAsync(item.Id, true, token);

        (await itemService.GetInboxAsync(token)).Should().BeEmpty();
        (await itemService.GetStarredAsync(token)).Should().BeEmpty();
        (await itemService.GetArchiveAsync(token)).Should().ContainSingle(archived => archived.Id == item.Id);

        await itemService.SetArchivedAsync(item.Id, false, token);

        (await itemService.GetArchiveAsync(token)).Should().BeEmpty();
        (await itemService.GetInboxAsync(token)).Should().ContainSingle(restored => restored.Id == item.Id);
    }

    [Fact]
    public async Task AddingAnItemToAProject_TakesItOutOfTheInbox_AndRemovingItsLastProjectPutsItBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var garden = await projectService.CreateAsync("Garden", token);
        var item = await itemService.CaptureAsync("Fix the fence", token);

        await itemService.SetInProjectAsync(item.Id, house.Id, true, token);
        await itemService.SetInProjectAsync(item.Id, garden.Id, true, token);
        await itemService.SetInProjectAsync(item.Id, garden.Id, true, token);

        (await itemService.GetInboxAsync(token)).Should().BeEmpty();
        var listed = (await itemService.GetProjectItemsAsync(house.Id, token)).Should().ContainSingle().Subject;
        listed.Projects.Select(project => project.Name).Should().BeEquivalentTo("House", "Garden");

        await itemService.SetInProjectAsync(item.Id, house.Id, false, token);

        (await itemService.GetProjectItemsAsync(house.Id, token)).Should().BeEmpty();
        (await itemService.GetInboxAsync(token)).Should().BeEmpty();

        await itemService.SetInProjectAsync(item.Id, garden.Id, false, token);

        (await itemService.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
    }

    [Fact]
    public async Task MovingAnItem_ChangesItsProject_AndMovingItToTheInboxTakesItOutOfTheProject()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var itemService = services.GetRequiredService<ItemService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var garden = await projectService.CreateAsync("Garden", token);
        var item = await itemService.CaptureAsync("Fix the fence", token);

        await using var context = database.CreateContext();
        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == user.Id && project.IsInbox, token);

        await itemService.MoveToProjectAsync(item.Id, inbox.Id, house.Id, token);

        (await itemService.GetInboxAsync(token)).Should().BeEmpty();
        (await itemService.GetProjectItemsAsync(house.Id, token)).Should().ContainSingle();

        await itemService.MoveToProjectAsync(item.Id, house.Id, garden.Id, token);
        await itemService.MoveToProjectAsync(item.Id, house.Id, inbox.Id, token);

        (await itemService.GetProjectItemsAsync(house.Id, token)).Should().BeEmpty();
        (await itemService.GetProjectItemsAsync(garden.Id, token)).Should().ContainSingle();

        await itemService.MoveToProjectAsync(item.Id, garden.Id, inbox.Id, token);

        (await itemService.GetProjectItemsAsync(garden.Id, token)).Should().BeEmpty();
        (await itemService.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
    }

    [Fact]
    public async Task AnItem_CannotBePutInAnotherUsersProject()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ownerServices = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var strangerItems = strangerServices.GetRequiredService<ItemService>();
        var project = await ownerServices.GetRequiredService<ProjectService>().CreateAsync("Private", token);
        var item = await strangerItems.CaptureAsync("Mine", token);

        await strangerItems.SetInProjectAsync(item.Id, project.Id, true, token);
        var capture = () => strangerItems.CaptureAsync("Sneaky", project.Id, token);

        await capture.Should().ThrowAsync<InvalidOperationException>();
        (await strangerItems.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
        (await ownerServices.GetRequiredService<ItemService>().GetProjectItemsAsync(project.Id, token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AnotherUsersItems_AreNeitherListedNorChanged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ownerServices = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var ownerItems = ownerServices.GetRequiredService<ItemService>();
        var strangerItems = strangerServices.GetRequiredService<ItemService>();
        var item = await ownerItems.CaptureAsync("Private", token);

        await strangerItems.SetDoneAsync(item.Id, true, token);
        await strangerItems.SetStarredAsync(item.Id, true, token);
        await strangerItems.SetArchivedAsync(item.Id, true, token);

        (await strangerItems.GetInboxAsync(token)).Should().BeEmpty();
        (await strangerItems.GetStarredAsync(token)).Should().BeEmpty();
        (await strangerItems.GetArchiveAsync(token)).Should().BeEmpty();

        var untouched = (await ownerItems.GetInboxAsync(token)).Should().ContainSingle().Subject;
        untouched.IsDone.Should().BeFalse();
        untouched.IsStarred.Should().BeFalse();
    }

    [Fact]
    public async Task AnItem_IsReadWithItsProjectsAndLabels_AndItsTitleAndBodyAreChanged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var urgent = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.ProjectId == house.Id && label.Name == "urgent");
        var captured = await itemService.CaptureAsync("Fix the guter", house.Id, token);
        await itemService.SetLabelAsync(captured.Id, urgent.Id, true, token);

        await itemService.RewriteAsync(captured, "  Fix the gutter ", "Call **two** roofers.", token);

        var item = await itemService.GetAsync(captured.Id, token);

        item.Should().NotBeNull();
        item.Title.Should().Be("Fix the gutter");
        item.Body.Should().Be("Call **two** roofers.");
        item.Projects.Should().ContainSingle(project => project.Id == house.Id);
        item.Labels.Should().ContainSingle(label => label.Id == urgent.Id);
    }

    [Fact]
    public async Task ASave_WithAnEmptyTitleOrTooLongABody_IsRefused_AndAnotherUsersItemIsNotReadOrChanged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ownerServices = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var ownerItems = ownerServices.GetRequiredService<ItemService>();
        var strangerItems = strangerServices.GetRequiredService<ItemService>();
        var item = await ownerItems.CaptureAsync("Private", token);

        var emptyTitle = () => ownerItems.RewriteAsync(item, "   ", "", token);
        var longBody = () => ownerItems.RewriteAsync(item, "Private", new string('x', Item.BodyMaxLength + 1), token);
        var taken = await strangerItems.RewriteAsync(item, "Taken", "Mine now", token);

        await emptyTitle.Should().ThrowAsync<ArgumentException>();
        await longBody.Should().ThrowAsync<ArgumentException>();
        taken.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));
        (await strangerItems.GetAsync(item.Id, token)).Should().BeNull();
        (await ownerItems.GetAsync(item.Id, token)).Should().Match<Item>(stored => stored.Title == "Private" && stored.Body == "");
    }

    [Fact]
    public async Task SeveralItems_AreMarkedDoneArchivedAndAddedToAProject_AtOnce()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var idea = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.Project!.IsInbox && label.Name == "idea");
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var third = await itemService.CaptureAsync("Third", token);
        var foreign = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);
        await itemService.SetLabelAsync(first.Id, idea.Id, true, token);
        int[] chosen = [first.Id, second.Id, foreign.Id];

        await itemService.SetDoneAsync(chosen, true, token);
        await itemService.AddToProjectAsync(chosen, house.Id, token);

        // The two chosen items left the inbox for the house, and the inbox's label stayed behind.
        var inHouse = await itemService.GetProjectItemsAsync(house.Id, token);
        inHouse.Select(item => item.Id).Should().BeEquivalentTo([first.Id, second.Id]);
        inHouse.Should().OnlyContain(item => item.IsDone && item.Labels.Count == 0);
        (await itemService.GetInboxAsync(token)).Should().ContainSingle(item => item.Id == third.Id && !item.IsDone);

        await itemService.SetArchivedAsync(chosen, true, token);

        (await itemService.GetProjectItemsAsync(house.Id, token)).Should().BeEmpty();
        (await itemService.GetArchiveAsync(token)).Select(item => item.Id).Should().BeEquivalentTo([first.Id, second.Id]);
        (await strangerServices.GetRequiredService<ItemService>().GetInboxAsync(token)).Should().ContainSingle(item => item.Id == foreign.Id && !item.IsDone);
    }

    [Fact]
    public async Task ALabelByName_GoesOnFromTheNamedProject_AndIsMadeWhereTheProjectHasNone()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        await labelService.CreateAsync(garden.Id, "autumn", Colour.Plane, token);
        var item = await itemService.CaptureAsync("In both", house.Id, token);
        await itemService.SetInProjectAsync(item.Id, garden.Id, true, token);

        // The house has an "urgent", so that one goes on, once however often it is dropped, and the garden's does not.
        await itemService.AddLabelByNameAsync(item.Id, "urgent", Colour.Slate, house.Id, token);
        await itemService.AddLabelByNameAsync(item.Id, "URGENT", Colour.Slate, house.Id, token);

        (await itemService.GetAsync(item.Id, token))!.Labels.Should().ContainSingle().Which.ProjectId.Should().Be(house.Id);

        // The house has no "autumn": it gets one, in the colour that came with the name.
        await itemService.AddLabelByNameAsync(item.Id, "autumn", Colour.Plane, house.Id, token);

        var labels = await labelService.GetLabelsAsync(token);
        var made = labels.Single(label => label.ProjectId == house.Id && label.Name == "autumn");
        made.Colour.Should().Be(Colour.Plane);
        (await itemService.GetAsync(item.Id, token))!.Labels.Select(label => label.Id).Should().Contain(made.Id).And.HaveCount(2);

        // Without a project, every project of the item that has the name gives its label.
        await itemService.AddLabelByNameAsync(item.Id, "waiting", Colour.Slate, null, token);

        (await itemService.GetAsync(item.Id, token))!.Labels.Where(label => label.Name == "waiting").Select(label => label.ProjectId).Should().BeEquivalentTo([house.Id, garden.Id]);
    }

    [Fact]
    public async Task ALabelByName_IsNotPutOn_ThroughAProjectTheItemIsNotIn_OrOnAnotherUsersItem()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var item = await itemService.CaptureAsync("In the house", house.Id, token);
        var foreign = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);

        await itemService.AddLabelByNameAsync(item.Id, "urgent", Colour.Slate, garden.Id, token);
        await itemService.AddLabelByNameAsync(foreign.Id, "urgent", Colour.Slate, null, token);

        (await itemService.GetAsync(item.Id, token))!.Labels.Should().BeEmpty();
        (await strangerServices.GetRequiredService<ItemService>().GetAsync(foreign.Id, token))!.Labels.Should().BeEmpty();
    }

    [Fact]
    public async Task ASearch_FindsEveryWord_InTheTitleOrTheBody_TheArchivedToo()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var inTitle = await itemService.CaptureAsync("Call the plumber about the boiler", token);
        var inBody = await itemService.CaptureAsync("Kitchen", token);
        await itemService.RewriteAsync(inBody, "Kitchen", "The PLUMBER said the boiler is fine.", token);
        var archived = await itemService.CaptureAsync("Boiler manual from the plumber", token);
        await itemService.SetArchivedAsync(archived.Id, true, token);
        await itemService.CaptureAsync("Call the plumber", token);
        await strangerServices.GetRequiredService<ItemService>().CaptureAsync("The plumber and the boiler", token);

        var found = await itemService.GetMatchingAsync("  boiler   plumb ", token);

        found.Select(item => item.Id).Should().Equal(archived.Id, inBody.Id, inTitle.Id);
        found.Should().OnlyContain(item => item.Projects.Count == 1);
    }

    [Fact]
    public async Task ASearch_TakesAWildcardAsItIsWritten_AndFindsNothingWithoutAWord()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var percent = await itemService.CaptureAsync("Save 20% on paint", token);
        var underscore = await itemService.CaptureAsync("Rename user_id", token);
        var bracket = await itemService.CaptureAsync("Tidy [draft] notes", token);
        await itemService.CaptureAsync("Plain", token);

        (await itemService.GetMatchingAsync("%", token)).Select(item => item.Id).Should().Equal(percent.Id);
        (await itemService.GetMatchingAsync("r_i", token)).Select(item => item.Id).Should().Equal(underscore.Id);
        (await itemService.GetMatchingAsync("[draft]", token)).Select(item => item.Id).Should().Equal(bracket.Id);
        (await itemService.GetMatchingAsync("   ", token)).Should().BeEmpty();
        (await itemService.GetMatchingAsync(null, token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AListTypedAfterTheTitle_IsStoredAsTheNotes()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();

        await itemService.CaptureAsync("Plot improvements: - Add a dropdown - Check the names", token);

        var item = (await itemService.GetInboxAsync(token)).Should().ContainSingle().Subject;
        item.Title.Should().Be("Plot improvements");
        item.Body.Should().Be("- Add a dropdown\n- Check the names");
    }

    [Fact]
    public async Task AFilter_FindsWhatItsPageShows_AndWordsNarrowIt()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Plot improvements", token);
        var label = await services.GetRequiredService<LabelService>().CreateAsync(project.Id, "To Do", Colour.Sky, token);

        var fence = await itemService.CaptureAsync("Mend the fence", project.Id, token);
        var gate = await itemService.CaptureAsync("Paint the gate", project.Id, token);
        var archived = await itemService.CaptureAsync("Paint the shed", project.Id, token);
        var inInbox = await itemService.CaptureAsync("Paint the hall", token);

        foreach (var item in new[] { fence, gate, archived })
        {
            await itemService.SetLabelAsync(item.Id, label.Id, true, token);
        }

        await itemService.SetArchivedAsync(archived.Id, true, token);
        await itemService.SetStarredAsync(gate.Id, true, token);

        await ShouldFindAsync("label:to-do", gate, fence);
        await ShouldFindAsync("label:to-do paint", gate);
        await ShouldFindAsync("project:plot-improvements", gate, fence);
        await ShouldFindAsync("Project:Plot-Improvements label:TO-DO fence", fence);
        await ShouldFindAsync("is:starred", gate);
        await ShouldFindAsync("in:inbox paint", inInbox);
        await ShouldFindAsync("in:archive", archived);
        await ShouldFindAsync("label:to-do in:archive", archived);
        await ShouldFindAsync("paint", inInbox, archived, gate);
        await ShouldFindAsync("label:to-do hall");
        await ShouldFindAsync("label:to");

        async Task ShouldFindAsync(string text, params Item[] expected) =>
            (await itemService.GetMatchingAsync(text, token)).Select(item => item.Id).Should().Equal(expected.Select(item => item.Id), $"the search was \"{text}\"");
    }

    [Fact]
    public async Task OpenItems_AreCounted_WithoutTheDoneTheArchivedAndAnotherUsers()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var idea = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.Project!.IsInbox && label.Name == "idea");
        var open = await itemService.CaptureAsync("Open", token);
        var starred = await itemService.CaptureAsync("Starred", token);
        var done = await itemService.CaptureAsync("Done", token);
        var archived = await itemService.CaptureAsync("Archived", token);
        var inHouse = await itemService.CaptureAsync("In the house", house.Id, token);
        var strangers = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);
        await strangerServices.GetRequiredService<ItemService>().SetArchivedAsync(strangers.Id, true, token);

        (await itemService.GetOpenCountsAsync(token)).Should().BeEquivalentTo(new { Inbox = 4, Starred = 0, Archived = 0 });

        foreach (var item in new[] { open, starred, done, archived })
        {
            await itemService.SetLabelAsync(item.Id, idea.Id, true, token);
        }

        await itemService.SetStarredAsync(starred.Id, true, token);
        await itemService.SetStarredAsync(done.Id, true, token);
        await itemService.SetStarredAsync(inHouse.Id, true, token);
        await itemService.SetDoneAsync(done.Id, true, token);
        await itemService.SetArchivedAsync(archived.Id, true, token);

        var counts = await itemService.GetOpenCountsAsync(token);

        counts.Inbox.Should().Be(2);
        counts.Starred.Should().Be(2);
        counts.Archived.Should().Be(1);
        counts.OfProject(house.Id).Should().Be(1);
        counts.OfProject(garden.Id).Should().Be(0);
        counts.OfLabel("idea").Should().Be(2);
        counts.OfLabel("IDEA").Should().Be(2);
        counts.OfLabel("urgent").Should().Be(0);
    }

    [Fact]
    public async Task AnItemWithALabelOfOneNameFromTwoProjects_IsCountedOnceUnderThatName()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var labels = await services.GetRequiredService<LabelService>().GetLabelsAsync(token);
        var shared = await itemService.CaptureAsync("In both", house.Id, token);
        var single = await itemService.CaptureAsync("In the garden", garden.Id, token);
        await itemService.SetInProjectAsync(shared.Id, garden.Id, true, token);

        await itemService.SetLabelAsync(shared.Id, labels.Single(label => label.ProjectId == house.Id && label.Name == "urgent").Id, true, token);
        await itemService.SetLabelAsync(shared.Id, labels.Single(label => label.ProjectId == garden.Id && label.Name == "urgent").Id, true, token);
        await itemService.SetLabelAsync(single.Id, labels.Single(label => label.ProjectId == garden.Id && label.Name == "urgent").Id, true, token);

        var counts = await itemService.GetOpenCountsAsync(token);

        counts.OfLabel("urgent").Should().Be(2);
        counts.OfProject(house.Id).Should().Be(1);
        counts.OfProject(garden.Id).Should().Be(2);
        counts.Inbox.Should().Be(0);
    }
}