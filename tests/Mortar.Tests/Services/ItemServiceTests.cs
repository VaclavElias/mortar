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
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var timesRaised = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => timesRaised += change.Kind == DataChange.ItemCaptured ? 1 : 0;

        var captured = await itemService.CaptureAsync("  Renew the car insurance  ", token);

        timesRaised.Should().Be(1);

        await using var context = database.CreateContext();
        var stored = await context.Items.Include(item => item.Placements).ThenInclude(placement => placement.Project).SingleAsync(item => item.Id == captured.Id, token);

        stored.Title.Should().Be("Renew the car insurance");
        stored.OwnerId.Should().Be(user.Id);
        stored.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        stored.Placements.Should().ContainSingle().Which.Should().Match<ItemProject>(placement => placement.Project!.IsInbox && placement.OwnerId == user.Id);
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle(item => item.Id == captured.Id);
    }

    [Fact]
    public async Task EveryChangeToAnItem_IsAnnounced_SoWhatCountsItemsCountsAgain()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var label = await services.GetRequiredService<LabelService>().CreateAsync(project.Id, "later", Colour.Slate, token);
        var item = await itemService.CaptureAsync("Renew the car insurance", token);
        var announced = new List<DataChange>();
        services.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        await itemService.RewriteAsync(item, "Renew the insurance", "Notes", token);
        await itemService.SetDoneAsync(item.Id, true, token);
        await itemService.SetStarredAsync(item.Id, true, token);
        await itemService.SetStarredAsync(item.Id, false, token);
        await itemService.SetArchivedAsync([item.Id], true, token);
        await placementService.SetInProjectAsync(item.Id, project.Id, true, token);
        await placementService.SetLabelAsync(item.Id, label.Id, true, token);
        await placementService.AddLabelByNameAsync(item.Id, "soon", Colour.Sky, project.Id, token);
        await placementService.SetInProjectAsync(item.Id, project.Id, false, token);

        announced.Should().HaveCount(9).And.OnlyContain(change => change == DataChange.Items);

        // An item that is not there changes nothing, and a second star is no change either.
        await itemService.SetStarredAsync(item.Id, true, token);
        announced.Clear();

        await itemService.SetStarredAsync(item.Id, true, token);
        await placementService.SetInProjectAsync(int.MaxValue, project.Id, true, token);
        await placementService.SetLabelAsync(int.MaxValue, label.Id, true, token);

        announced.Should().BeEmpty();
    }

    [Fact]
    public async Task AChange_NamesTheItemsItIsAbout_SoAPageKnowsWhichRowsToLookAt()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var label = await services.GetRequiredService<LabelService>().CreateAsync(project.Id, "later", Colour.Slate, token);
        var heard = new List<ChangeNotice>();
        services.GetRequiredService<ChangeNotifier>().Changed += heard.Add;

        var insurance = await itemService.CaptureAsync("Renew the car insurance", token);
        var boiler = await itemService.CaptureAsync("Service the boiler", project.Id, token);

        heard.Should().HaveCount(2).And.OnlyContain(notice => notice.Kind == DataChange.ItemCaptured && !notice.IsFromElsewhere);
        heard[0].ItemIds.Should().Equal(insurance.Id);
        heard[1].ItemIds.Should().Equal(boiler.Id);
        heard.Clear();

        await itemService.RewriteAsync(insurance, "Renew the insurance", "Notes", token);
        await itemService.SetDoneAsync(insurance.Id, true, token);
        await itemService.SetStarredAsync(insurance.Id, true, token);
        await itemService.SetStarredAsync(insurance.Id, false, token);
        await placementService.SetInProjectAsync(insurance.Id, project.Id, true, token);
        await placementService.SetLabelAsync(insurance.Id, label.Id, true, token);
        await placementService.AddLabelByNameAsync(insurance.Id, "soon", Colour.Sky, project.Id, token);

        heard.Where(notice => notice.Kind == DataChange.Items).Should().HaveCount(7).And.OnlyContain(notice => notice.ItemIds.Single() == insurance.Id && !notice.IsFromElsewhere);
        heard.Clear();

        // A change of several items names all it was asked for, the one that was so already too: a page reads what is stored.
        await itemService.SetDoneAsync([insurance.Id, boiler.Id], true, token);
        await itemService.SetArchivedAsync([insurance.Id, boiler.Id], true, token);
        await placementService.AddToProjectAsync([insurance.Id, boiler.Id], garden.Id, token);
        await itemService.DeleteAsync([insurance.Id, boiler.Id], token);

        heard.Should().HaveCount(4).And.OnlyContain(notice => notice.Kind == DataChange.Items);
        heard.Should().AllSatisfy(notice => notice.ItemIds.Should().BeEquivalentTo([insurance.Id, boiler.Id]));
    }

    // As the app is registered: one relay for all, and for each window a scope with a notifier of its own.
    [Fact]
    public async Task AChangeInOneWindow_IsSaidInTheUsersOtherWindow_AndNotInAnotherUsers()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var app = services;
        var (othersServices, somebodyElse) = await database.CreateServicesForNewUserAsync(token);
        await othersServices.DisposeAsync();

        await using var otherWindow = app.CreateAsyncScope();
        otherWindow.ServiceProvider.GetRequiredService<CurrentUser>().Set(MortarPrincipal.Create(user));
        await using var strangersWindow = app.CreateAsyncScope();
        strangersWindow.ServiceProvider.GetRequiredService<CurrentUser>().Set(MortarPrincipal.Create(somebodyElse));

        var relay = app.GetRequiredService<ChangeRelay>();
        var heardHere = JoinAndListen(relay, user, app);
        var heardThere = JoinAndListen(relay, user, otherWindow.ServiceProvider);
        var heardByStranger = JoinAndListen(relay, somebodyElse, strangersWindow.ServiceProvider);

        var item = await otherWindow.ServiceProvider.GetRequiredService<ItemService>().CaptureAsync("Renew the car insurance", token);

        heardThere.Should().ContainSingle().Which.IsFromElsewhere.Should().BeFalse();
        heardHere.Should().ContainSingle().Which.Should().Match<ChangeNotice>(notice => notice.Kind == DataChange.ItemCaptured && notice.IsFromElsewhere && notice.ItemIds.Single() == item.Id);
        heardByStranger.Should().BeEmpty();
        (await app.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
    }

    [Fact]
    public async Task AStarGivenTwiceAtTheSameMoment_IsOneStar_AndNoError()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var _ = services;
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var item = await itemService.CaptureAsync("Renew the car insurance", token);

        // The other window's star goes in after this one saw none and before its own is sent.
        var otherWindow = new BeforeCommand(BeforeCommand.InsertsInto("ItemStars"), () => itemService.SetStarredAsync(item.Id, true, token));
        await using var starring = database.CreateServicesFor(user, otherWindow);
        var announced = new List<DataChange>();
        starring.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        await starring.GetRequiredService<ItemService>().SetStarredAsync(item.Id, true, token);

        otherWindow.Matches.Should().Be(1, "this window had seen no star before the other one gave it");
        announced.Should().BeEmpty("the star is the other window's, which said so itself");
        (await itemQueries.GetStarredAsync(token)).Should().ContainSingle(starred => starred.Id == item.Id);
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
    public async Task DoneAndStarred_AreStored_AndStarredItemsAreListed()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var plain = await itemService.CaptureAsync("Plain", token);
        var starred = await itemService.CaptureAsync("Starred", token);

        await itemService.SetStarredAsync(starred.Id, true, token);
        await itemService.SetDoneAsync(starred.Id, true, token);

        var listed = (await itemQueries.GetStarredAsync(token)).Should().ContainSingle().Subject;
        listed.Id.Should().Be(starred.Id);
        listed.IsDone.Should().BeTrue();
        (await itemQueries.GetAsync(starred.Id, token))!.UpdatedAt.Should().BeOnOrAfter(listed.CreatedAt);
        (await itemQueries.GetInboxAsync(token)).Should().Contain(item => item.Id == plain.Id && !item.IsStarred && !item.IsDone);

        await itemService.SetStarredAsync(starred.Id, false, token);

        (await itemQueries.GetStarredAsync(token)).Should().BeEmpty();
    }

    [Fact]
    public async Task SeveralItems_AreStarredAtOnce_AndWhatIsSoAlreadyOrIsNotThereIsPassedOver()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var third = await itemService.CaptureAsync("Third", token);
        await itemService.SetStarredAsync(first.Id, true, token);
        var announced = new List<ChangeNotice>();
        services.GetRequiredService<ChangeNotifier>().Changed += announced.Add;

        var given = await itemService.SetStarredAsync([first.Id, second.Id, third.Id, int.MaxValue], true, token);

        given.Should().Be(ItemsChangeResult.Of(2, 2));
        (await itemQueries.GetStarredAsync(token)).Select(item => item.Id).Should().BeEquivalentTo([first.Id, second.Id, third.Id]);
        announced.Should().ContainSingle().Which.Kind.Should().Be(DataChange.Items);

        // A second press changes nothing and says nothing.
        (await itemService.SetStarredAsync([first.Id, second.Id], true, token)).Changed.Should().Be(0);
        announced.Should().ContainSingle();

        var taken = await itemService.SetStarredAsync([first.Id, second.Id], false, token);

        taken.Should().Be(ItemsChangeResult.Of(2, 0));
        (await itemQueries.GetStarredAsync(token)).Should().ContainSingle().Which.Id.Should().Be(third.Id);
    }

    [Fact]
    public async Task AnArchivedItem_LeavesTheInboxAndTheStarredList_AndComesBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var item = await itemService.CaptureAsync("Old news", token);
        await itemService.SetStarredAsync(item.Id, true, token);

        await itemService.SetArchivedAsync(item.Id, true, token);

        (await itemQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await itemQueries.GetStarredAsync(token)).Should().BeEmpty();
        (await itemQueries.GetArchiveAsync(token)).Should().ContainSingle(archived => archived.Id == item.Id);

        await itemService.SetArchivedAsync(item.Id, false, token);

        (await itemQueries.GetArchiveAsync(token)).Should().BeEmpty();
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle(restored => restored.Id == item.Id);
    }

    [Fact]
    public async Task AddingAnItemToAProject_TakesItOutOfTheInbox_AndRemovingItsLastProjectPutsItBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var garden = await projectService.CreateAsync("Garden", token);
        var item = await itemService.CaptureAsync("Fix the fence", token);

        await placementService.SetInProjectAsync(item.Id, house.Id, true, token);
        await placementService.SetInProjectAsync(item.Id, garden.Id, true, token);
        await placementService.SetInProjectAsync(item.Id, garden.Id, true, token);

        (await itemQueries.GetInboxAsync(token)).Should().BeEmpty();
        var listed = (await itemQueries.GetProjectItemsAsync(house.Id, token)).Should().ContainSingle().Subject;
        listed.Projects.Select(project => project.Name).Should().BeEquivalentTo("House", "Garden");

        await placementService.SetInProjectAsync(item.Id, house.Id, false, token);

        (await itemQueries.GetProjectItemsAsync(house.Id, token)).Should().BeEmpty();
        (await itemQueries.GetInboxAsync(token)).Should().BeEmpty();

        await placementService.SetInProjectAsync(item.Id, garden.Id, false, token);

        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
    }

    [Fact]
    public async Task MovingAnItem_ChangesItsProject_AndMovingItToTheInboxTakesItOutOfTheProject()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var garden = await projectService.CreateAsync("Garden", token);
        var item = await itemService.CaptureAsync("Fix the fence", token);

        await using var context = database.CreateContext();
        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == user.Id && project.IsInbox, token);

        await placementService.MoveToProjectAsync(item.Id, inbox.Id, house.Id, token);

        (await itemQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await itemQueries.GetProjectItemsAsync(house.Id, token)).Should().ContainSingle();

        await placementService.MoveToProjectAsync(item.Id, house.Id, garden.Id, token);
        await placementService.MoveToProjectAsync(item.Id, house.Id, inbox.Id, token);

        (await itemQueries.GetProjectItemsAsync(house.Id, token)).Should().BeEmpty();
        (await itemQueries.GetProjectItemsAsync(garden.Id, token)).Should().ContainSingle();

        await placementService.MoveToProjectAsync(item.Id, garden.Id, inbox.Id, token);

        (await itemQueries.GetProjectItemsAsync(garden.Id, token)).Should().BeEmpty();
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
    }

    [Fact]
    public async Task AnItem_CannotBePutInAnotherUsersProject()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ownerServices = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var strangerItems = strangerServices.GetRequiredService<ItemService>();
        var strangerPlacements = strangerServices.GetRequiredService<ItemPlacementService>();
        var strangerQueries = strangerServices.GetRequiredService<ItemQueries>();
        var project = await ownerServices.GetRequiredService<ProjectService>().CreateAsync("Private", token);
        var item = await strangerItems.CaptureAsync("Mine", token);

        await strangerPlacements.SetInProjectAsync(item.Id, project.Id, true, token);
        var capture = () => strangerItems.CaptureAsync("Sneaky", project.Id, token);

        await capture.Should().ThrowAsync<InvalidOperationException>();
        (await strangerQueries.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
        (await ownerServices.GetRequiredService<ItemQueries>().GetProjectItemsAsync(project.Id, token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AnotherUsersItems_AreNeitherListedNorChanged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ownerServices = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var ownerItems = ownerServices.GetRequiredService<ItemService>();
        var ownerQueries = ownerServices.GetRequiredService<ItemQueries>();
        var strangerItems = strangerServices.GetRequiredService<ItemService>();
        var strangerQueries = strangerServices.GetRequiredService<ItemQueries>();
        var item = await ownerItems.CaptureAsync("Private", token);

        await strangerItems.SetDoneAsync(item.Id, true, token);
        await strangerItems.SetStarredAsync(item.Id, true, token);
        await strangerItems.SetArchivedAsync(item.Id, true, token);

        (await strangerQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await strangerQueries.GetStarredAsync(token)).Should().BeEmpty();
        (await strangerQueries.GetArchiveAsync(token)).Should().BeEmpty();

        var untouched = (await ownerQueries.GetInboxAsync(token)).Should().ContainSingle().Subject;
        untouched.IsDone.Should().BeFalse();
        untouched.IsStarred.Should().BeFalse();
    }

    [Fact]
    public async Task AnItem_IsReadWithItsProjectsAndLabels_AndItsTitleAndBodyAreChanged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var urgent = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.ProjectId == house.Id && label.Name == "urgent");
        var captured = await itemService.CaptureAsync("Fix the guter", house.Id, token);
        await placementService.SetLabelAsync(captured.Id, urgent.Id, true, token);

        await itemService.RewriteAsync(captured, "  Fix the gutter ", "Call **two** roofers.", token);

        var item = await itemQueries.GetAsync(captured.Id, token);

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
        var ownerQueries = ownerServices.GetRequiredService<ItemQueries>();
        var strangerItems = strangerServices.GetRequiredService<ItemService>();
        var strangerQueries = strangerServices.GetRequiredService<ItemQueries>();
        var item = await ownerItems.CaptureAsync("Private", token);

        var emptyTitle = () => ownerItems.RewriteAsync(item, "   ", "", token);
        var longBody = () => ownerItems.RewriteAsync(item, "Private", new string('x', Item.BodyMaxLength + 1), token);
        var taken = await strangerItems.RewriteAsync(item, "Taken", "Mine now", token);

        await emptyTitle.Should().ThrowAsync<ArgumentException>();
        await longBody.Should().ThrowAsync<ArgumentException>();
        taken.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));
        (await strangerQueries.GetAsync(item.Id, token)).Should().BeNull();
        (await ownerQueries.GetAsync(item.Id, token)).Should().Match<ItemDetails>(stored => stored.Title == "Private" && stored.Body == "");
    }

    [Fact]
    public async Task SeveralItems_AreMarkedDoneArchivedAndAddedToAProject_AtOnce()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var idea = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.Project!.IsInbox && label.Name == "idea");
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var third = await itemService.CaptureAsync("Third", token);
        var foreign = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);
        await placementService.SetLabelAsync(first.Id, idea.Id, true, token);
        int[] chosen = [first.Id, second.Id, foreign.Id];

        await itemService.SetDoneAsync(chosen, true, token);
        await placementService.AddToProjectAsync(chosen, house.Id, token);

        // The two chosen items left the inbox for the house, and the inbox's label stayed behind.
        var inHouse = await itemQueries.GetProjectItemsAsync(house.Id, token);
        inHouse.Select(item => item.Id).Should().BeEquivalentTo([first.Id, second.Id]);
        inHouse.Should().OnlyContain(item => item.IsDone && item.Labels.Count == 0);
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle(item => item.Id == third.Id && !item.IsDone);

        await itemService.SetArchivedAsync(chosen, true, token);

        (await itemQueries.GetProjectItemsAsync(house.Id, token)).Should().BeEmpty();
        (await itemQueries.GetArchiveAsync(token)).Select(item => item.Id).Should().BeEquivalentTo([first.Id, second.Id]);
        (await strangerServices.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().ContainSingle(item => item.Id == foreign.Id && !item.IsDone);
    }

    [Fact]
    public async Task ALabelByName_GoesOnFromTheNamedProject_AndIsMadeWhereTheProjectHasNone()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        await labelService.CreateAsync(garden.Id, "autumn", Colour.Plane, token);
        var item = await itemService.CaptureAsync("In both", house.Id, token);
        await placementService.SetInProjectAsync(item.Id, garden.Id, true, token);

        // The house has an "urgent", so that one goes on, once however often it is dropped, and the garden's does not.
        await placementService.AddLabelByNameAsync(item.Id, "urgent", Colour.Slate, house.Id, token);
        await placementService.AddLabelByNameAsync(item.Id, "URGENT", Colour.Slate, house.Id, token);

        (await itemQueries.GetAsync(item.Id, token))!.Labels.Should().ContainSingle().Which.ProjectId.Should().Be(house.Id);

        // The house has no "autumn": it gets one, in the colour that came with the name.
        await placementService.AddLabelByNameAsync(item.Id, "autumn", Colour.Plane, house.Id, token);

        var labels = await labelService.GetLabelsAsync(token);
        var made = labels.Single(label => label.ProjectId == house.Id && label.Name == "autumn");
        made.Colour.Should().Be(Colour.Plane);
        (await itemQueries.GetAsync(item.Id, token))!.Labels.Select(label => label.Id).Should().Contain(made.Id).And.HaveCount(2);

        // Without a project, every project of the item that has the name gives its label.
        await placementService.AddLabelByNameAsync(item.Id, "waiting", Colour.Slate, null, token);

        (await itemQueries.GetAsync(item.Id, token))!.Labels.Where(label => label.Name == "waiting").Select(label => label.ProjectId).Should().BeEquivalentTo([house.Id, garden.Id]);
    }

    [Fact]
    public async Task ALabelByName_IsNotPutOn_ThroughAProjectTheItemIsNotIn_OrOnAnotherUsersItem()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var item = await itemService.CaptureAsync("In the house", house.Id, token);
        var foreign = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);

        await placementService.AddLabelByNameAsync(item.Id, "urgent", Colour.Slate, garden.Id, token);
        await placementService.AddLabelByNameAsync(foreign.Id, "urgent", Colour.Slate, null, token);

        (await itemQueries.GetAsync(item.Id, token))!.Labels.Should().BeEmpty();
        (await strangerServices.GetRequiredService<ItemQueries>().GetAsync(foreign.Id, token))!.Labels.Should().BeEmpty();
    }

    [Fact]
    public async Task AListTypedAfterTheTitle_IsStoredAsTheNotes()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();

        await itemService.CaptureAsync("Plot improvements: - Add a dropdown - Check the names", token);

        var item = (await itemQueries.GetInboxAsync(token)).Should().ContainSingle().Subject;
        item.Title.Should().Be("Plot improvements");
        item.Body.Should().Be("- Add a dropdown\n- Check the names");
    }

    [Fact]
    public async Task AChange_SaysHowItEnded()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var foreignProject = await strangerServices.GetRequiredService<ProjectService>().CreateAsync("Private", token);
        var ofHouse = await labelService.CreateAsync(house.Id, "soon", Colour.Sky, token);
        var ofGarden = await labelService.CreateAsync(garden.Id, "autumn", Colour.Plane, token);
        var item = await itemService.CaptureAsync("Fix the fence", token);
        var foreign = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);

        // Stored the first time and no change the second; nothing is said of an item that is another's or gone.
        (await itemService.SetStarredAsync(item.Id, true, token)).Should().Be(ChangeOutcome.Saved);
        (await itemService.SetStarredAsync(item.Id, true, token)).Should().Be(ChangeOutcome.Unchanged);
        (await itemService.SetStarredAsync(item.Id, false, token)).Should().Be(ChangeOutcome.Saved);
        (await itemService.SetStarredAsync(item.Id, false, token)).Should().Be(ChangeOutcome.Unchanged);
        (await itemService.SetStarredAsync(foreign.Id, true, token)).Should().Be(ChangeOutcome.Unavailable);
        (await itemService.SetStarredAsync(foreign.Id, false, token)).Should().Be(ChangeOutcome.Unavailable);

        (await itemService.SetDoneAsync(item.Id, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.Saved, item.Id, true));
        (await itemService.SetDoneAsync(item.Id, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.Unchanged, item.Id, true));
        (await itemService.SetDoneAsync(foreign.Id, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, foreign.Id));

        (await itemService.SetArchivedAsync(item.Id, true, token)).Should().Be(ChangeOutcome.Saved);
        (await itemService.SetArchivedAsync(item.Id, true, token)).Should().Be(ChangeOutcome.Unchanged);
        (await itemService.SetArchivedAsync(foreign.Id, true, token)).Should().Be(ChangeOutcome.Unavailable);
        (await itemService.SetArchivedAsync(int.MaxValue, true, token)).Should().Be(ChangeOutcome.Unavailable);

        // A project of the item's owner takes it; somebody else's is not there to go to or to leave.
        (await placementService.SetInProjectAsync(item.Id, house.Id, true, token)).Should().Be(ChangeOutcome.Saved);
        (await placementService.SetInProjectAsync(item.Id, house.Id, true, token)).Should().Be(ChangeOutcome.Unchanged);
        (await placementService.SetInProjectAsync(item.Id, garden.Id, false, token)).Should().Be(ChangeOutcome.Unchanged, "the item is not in the garden");
        (await placementService.SetInProjectAsync(item.Id, foreignProject.Id, true, token)).Should().Be(ChangeOutcome.Unavailable);
        (await placementService.SetInProjectAsync(item.Id, foreignProject.Id, false, token)).Should().Be(ChangeOutcome.Unavailable);
        (await placementService.MoveToProjectAsync(item.Id, garden.Id, house.Id, token)).Should().Be(ChangeOutcome.Unchanged, "the item is not in the garden");
        (await placementService.MoveToProjectAsync(item.Id, house.Id, foreignProject.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await placementService.MoveToProjectAsync(item.Id, house.Id, garden.Id, token)).Should().Be(ChangeOutcome.Saved);

        // A label of a project that holds the item goes on; one of another project does not.
        (await placementService.SetLabelAsync(item.Id, ofGarden.Id, true, token)).Should().Be(ChangeOutcome.Saved);
        (await placementService.SetLabelAsync(item.Id, ofGarden.Id, true, token)).Should().Be(ChangeOutcome.Unchanged);
        (await placementService.SetLabelAsync(item.Id, ofHouse.Id, true, token)).Should().Be(ChangeOutcome.Unavailable);
        (await placementService.SetLabelAsync(item.Id, ofHouse.Id, false, token)).Should().Be(ChangeOutcome.Unchanged, "the label is not on the item");
        (await placementService.SetLabelAsync(foreign.Id, ofGarden.Id, true, token)).Should().Be(ChangeOutcome.Unavailable);
        (await placementService.AddLabelByNameAsync(item.Id, "autumn", Colour.Plane, garden.Id, token)).Should().Be(ChangeOutcome.Unchanged);
        (await placementService.AddLabelByNameAsync(item.Id, "brand new", Colour.Slate, garden.Id, token)).Should().Be(ChangeOutcome.Saved);
        (await placementService.AddLabelByNameAsync(item.Id, "brand new", Colour.Slate, house.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await placementService.AddLabelByNameAsync(foreign.Id, "brand new", Colour.Slate, null, token)).Should().Be(ChangeOutcome.Unavailable);

        // Only its owner deletes an item, and once: nothing is said of one that is another's or gone.
        (await itemService.DeleteAsync(foreign.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await itemService.DeleteAsync(item.Id, token)).Should().Be(ChangeOutcome.Saved);
        (await itemService.DeleteAsync(item.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await itemService.SetDoneAsync(item.Id, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, item.Id));
    }

    [Fact]
    public async Task AChangeToSeveralItems_SaysHowManyItChanged_AndHowManyItPassedOver()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var foreignProject = await strangerServices.GetRequiredService<ProjectService>().CreateAsync("Private", token);
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var foreign = await strangerServices.GetRequiredService<ItemService>().CaptureAsync("Somebody else's", token);
        await itemService.SetDoneAsync(second.Id, true, token);

        // Two of the user's own, one of them done already, somebody else's item and one that is not there.
        int[] chosen = [first.Id, second.Id, foreign.Id, int.MaxValue];
        int[] own = [first.Id, second.Id];

        (await itemService.SetDoneAsync(chosen, true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 1, PassedOver: 2));
        (await itemService.SetDoneAsync(chosen, true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unavailable, Changed: 0, PassedOver: 2));
        (await itemService.SetDoneAsync(own, true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unchanged));
        (await itemService.SetDoneAsync([], false, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unchanged));

        // An id given twice is one item.
        (await itemService.SetArchivedAsync([first.Id, first.Id, foreign.Id], true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 1, PassedOver: 1));

        (await placementService.AddToProjectAsync(chosen, house.Id, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 2, PassedOver: 2));
        (await placementService.AddToProjectAsync(chosen, house.Id, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unavailable, Changed: 0, PassedOver: 2));
        (await placementService.AddToProjectAsync(own, house.Id, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unchanged));

        // A project that cannot hold the items passes all of them over.
        (await placementService.AddToProjectAsync(own, foreignProject.Id, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unavailable, Changed: 0, PassedOver: 2));

        // A deletion takes the user's own, and a second one finds none of the four.
        (await itemService.DeleteAsync(chosen, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 2, PassedOver: 2));
        (await itemService.DeleteAsync(chosen, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unavailable, Changed: 0, PassedOver: 4));
        (await itemService.DeleteAsync([], token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unchanged));
        (await strangerServices.GetRequiredService<ItemQueries>().GetAsync(foreign.Id, token)).Should().NotBeNull();
    }

    [Fact]
    public async Task AChangeThatChangesNothing_IsNotWritten_AndTheItemKeepsTheTimeOfItsLastChange()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var item = await itemService.CaptureAsync("Fix the fence", house.Id, token);
        var before = (await itemQueries.GetAsync(item.Id, token))!.UpdatedAt;
        var announced = new List<DataChange>();
        services.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        // Long enough for a write to show: the time is kept to the millisecond.
        await Task.Delay(30, token);

        await itemService.SetDoneAsync(item.Id, false, token);
        await itemService.SetDoneAsync([item.Id], false, token);
        await itemService.SetArchivedAsync(item.Id, false, token);
        await placementService.SetInProjectAsync(item.Id, house.Id, true, token);
        await placementService.MoveToProjectAsync(item.Id, house.Id, house.Id, token);

        announced.Should().BeEmpty();
        (await itemQueries.GetAsync(item.Id, token))!.UpdatedAt.Should().Be(before);
    }

    [Fact]
    public async Task AnItem_SaysWhenItWasDoneAndArchived_UntilItIsOpenedAgainOrTakenOutOfTheArchive()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var monday = new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc);
        var tuesday = monday.AddDays(1);
        var wednesday = monday.AddDays(2);
        await using var onMonday = database.CreateServicesFor(user, new StandingClock(monday));
        await using var onTuesday = database.CreateServicesFor(user, new StandingClock(tuesday));
        await using var onWednesday = database.CreateServicesFor(user, new StandingClock(wednesday));
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var later = onWednesday.GetRequiredService<ItemService>();
        var item = await services.GetRequiredService<ItemService>().CaptureAsync("Fix the fence", token);
        var announced = new List<DataChange>();
        onWednesday.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        await onMonday.GetRequiredService<ItemService>().SetDoneAsync(item.Id, true, token);
        await onTuesday.GetRequiredService<ItemService>().SetArchivedAsync(item.Id, true, token);

        (await itemQueries.GetAsync(item.Id, token)).Should().Match<ItemDetails>(stored => stored.IsDone && stored.IsArchived && stored.DoneAt == monday && stored.ArchivedAt == tuesday && stored.UpdatedAt == tuesday);

        // The same commands again, two days on: the item is so already, and keeps the day it became so.
        (await later.SetDoneAsync(item.Id, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.Unchanged, item.Id, true));
        (await later.SetDoneAsync([item.Id], true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unchanged));
        (await later.SetArchivedAsync(item.Id, true, token)).Should().Be(ChangeOutcome.Unchanged);
        (await later.SetArchivedAsync([item.Id], true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Unchanged));

        announced.Should().BeEmpty();
        (await itemQueries.GetAsync(item.Id, token)).Should().Match<ItemDetails>(stored => stored.DoneAt == monday && stored.ArchivedAt == tuesday && stored.UpdatedAt == tuesday);

        // Opened again, it says no time; the archive's is left as it was until the item is taken out.
        await later.SetDoneAsync(item.Id, false, token);

        (await itemQueries.GetAsync(item.Id, token)).Should().Match<ItemDetails>(stored => !stored.IsDone && stored.DoneAt == null && stored.ArchivedAt == tuesday && stored.UpdatedAt == wednesday);

        await later.SetArchivedAsync(item.Id, false, token);

        (await itemQueries.GetAsync(item.Id, token)).Should().Match<ItemDetails>(stored => !stored.IsArchived && stored.DoneAt == null && stored.ArchivedAt == null);
        announced.Should().Equal(DataChange.Items, DataChange.Items);
    }

    [Fact]
    public async Task ATick_SaysHowItEnded_AndWhatIsStored()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        await using var readOnly = database.CreateServicesFor(user, isReadOnly: true);
        await using var stranger = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var item = await itemService.CaptureAsync("Buy white paint", token);
        var announced = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => announced += change.Kind == DataChange.Items ? 1 : 0;

        var refused = await readOnly.GetRequiredService<ItemService>().SetDoneAsync(item.Id, true, token);
        var notTheirs = await stranger.GetRequiredService<ItemService>().SetDoneAsync(item.Id, true, token);
        var saved = await itemService.SetDoneAsync(item.Id, true, token);
        var again = await itemService.SetDoneAsync(item.Id, true, token);
        var back = await itemService.SetDoneAsync(item.Id, false, token);
        var gone = await itemService.SetDoneAsync(int.MaxValue, true, token);

        refused.Should().Be(new ItemDoneResult(ChangeOutcome.ReadOnly, item.Id));
        notTheirs.Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, item.Id));
        saved.Should().Be(new ItemDoneResult(ChangeOutcome.Saved, item.Id, true));
        again.Should().Be(new ItemDoneResult(ChangeOutcome.Unchanged, item.Id, true));
        back.Should().Be(new ItemDoneResult(ChangeOutcome.Saved, item.Id, false));
        gone.Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, int.MaxValue));

        // Only a tick that stored something is said to whoever counts items.
        announced.Should().Be(2);
        (await itemQueries.GetAsync(item.Id, token))!.IsDone.Should().BeFalse();
    }

    [Fact]
    public async Task ATickGivenInTwoWindowsAtTheSameMoment_IsCarriedOutOnce_AndKeepsTheTimeOfTheFirst()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var first = new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc);
        var item = await services.GetRequiredService<ItemService>().CaptureAsync("Fix the fence", token);
        await using var otherWindow = database.CreateServicesFor(user, new StandingClock(first));
        var otherTick = new BeforeCommand(BeforeCommand.IsItemUpdate, () => otherWindow.GetRequiredService<ItemService>().SetDoneAsync(item.Id, true, token));
        await using var ticking = database.CreateServicesFor(user, new StandingClock(first.AddMinutes(5)), otherTick);
        var announced = new List<DataChange>();
        ticking.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        // The other window's tick is stored just before this one's write is sent.
        var result = await ticking.GetRequiredService<ItemService>().SetDoneAsync(item.Id, true, token);

        otherTick.Matches.Should().Be(1);
        result.Should().Be(new ItemDoneResult(ChangeOutcome.Unchanged, item.Id, true));
        announced.Should().BeEmpty();
        (await services.GetRequiredService<ItemQueries>().GetAsync(item.Id, token)).Should().Match<ItemDetails>(stored => stored.DoneAt == first && stored.UpdatedAt == first);
    }

    [Fact]
    public async Task ATick_OnAnItemDeletedAtThatMoment_SaysThatItIsGone_AndThrowsNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var item = await services.GetRequiredService<ItemService>().CaptureAsync("Fix the fence", token);
        var deletion = new BeforeCommand(BeforeCommand.IsItemUpdate, () => services.GetRequiredService<ItemService>().DeleteAsync(item.Id, token));
        await using var ticking = database.CreateServicesFor(user, deletion);

        var result = await ticking.GetRequiredService<ItemService>().SetDoneAsync(item.Id, true, token);

        deletion.Matches.Should().Be(1);
        result.Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, item.Id));
    }

    [Fact]
    public async Task ADeletedItem_GoesFromEveryProject_WithItsLabelsThereAndEverybodysStar()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var (friendServices, friend) = await database.CreateServicesForNewUserAsync(token);
        await using var friendDisposal = friendServices;
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        await database.AddMemberAsync(house.Id, friend.Id, ProjectRole.Viewer, token);
        var item = await itemService.CaptureAsync("Fix the fence", house.Id, token);
        var kept = await itemService.CaptureAsync("Paint the door", house.Id, token);
        await placementService.SetInProjectAsync(item.Id, garden.Id, true, token);
        await placementService.AddLabelByNameAsync(item.Id, "soon", Colour.Sky, house.Id, token);
        await placementService.AddLabelByNameAsync(kept.Id, "soon", Colour.Sky, house.Id, token);
        await itemService.SetStarredAsync(item.Id, true, token);
        await friendServices.GetRequiredService<ItemService>().SetStarredAsync(item.Id, true, token);
        var announced = new List<DataChange>();
        services.GetRequiredService<ChangeNotifier>().Changed += notice => announced.Add(notice.Kind);

        // An item that is not archived is deleted as one that is: its window deletes it wherever it is.
        var outcome = await itemService.DeleteAsync(item.Id, token);

        outcome.Should().Be(ChangeOutcome.Saved);
        announced.Should().Equal(DataChange.Items);

        await using var context = database.CreateContext();

        (await context.Items.CountAsync(stored => stored.Id == item.Id, token)).Should().Be(0);
        (await context.ItemProjects.CountAsync(place => place.ItemId == item.Id, token)).Should().Be(0);
        (await context.ItemProjectLabels.CountAsync(use => use.ItemId == item.Id, token)).Should().Be(0);
        (await context.ItemStars.CountAsync(star => star.ItemId == item.Id, token)).Should().Be(0);

        // The label is still the project's, on the item that stays, and the other project is empty.
        (await itemQueries.GetProjectItemsAsync(house.Id, token)).Should().ContainSingle().Which.Should().Match<ItemSummary>(stays => stays.Id == kept.Id && stays.Labels.Single().Name == "soon");
        (await itemQueries.GetProjectItemsAsync(garden.Id, token)).Should().BeEmpty();
        (await itemQueries.GetStarredAsync(token)).Should().BeEmpty();
        (await friendServices.GetRequiredService<ItemQueries>().GetStarredAsync(token)).Should().BeEmpty();
    }

    // Joins a window's notifier to the relay, as the shell does for a circuit, and keeps what it says from then on.
    private static List<ChangeNotice> JoinAndListen(ChangeRelay relay, User user, IServiceProvider window)
    {
        var heard = new List<ChangeNotice>();
        var changes = window.GetRequiredService<ChangeNotifier>();
        changes.Changed += heard.Add;

        relay.Join(user.Id, changes, work => work());

        return heard;
    }
}