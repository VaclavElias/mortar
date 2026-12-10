namespace Mortar.Tests.Services;

public class ProjectServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ACreatedProject_HasItsNameTrimmed_TheDefaultLabels_AndIsListedByName()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var projectService = services.GetRequiredService<ProjectService>();
        var changes = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => changes += change == DataChange.Projects ? 1 : 0;

        var house = await projectService.CreateAsync("  House  ", token);
        var allotment = await projectService.CreateAsync("Allotment", token);

        var listed = await projectService.GetProjectsAsync(token);
        listed.Select(project => project.Id).Should().Equal(allotment.Id, house.Id);
        listed.Should().OnlyContain(project => !project.IsInbox);
        changes.Should().Be(2);

        await using var context = database.CreateContext();
        var stored = await context.Projects.Include(project => project.Labels).SingleAsync(project => project.Id == house.Id, token);
        stored.Name.Should().Be("House");
        stored.OwnerId.Should().Be(user.Id);
        stored.Labels.Select(label => label.Name).Should().BeEquivalentTo("urgent", "waiting", "idea", "someday");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyName_IsRefused(string name)
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;

        var act = () => services.GetRequiredService<ProjectService>().CreateAsync(name, token);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ARename_IsStored_ButNeverForTheInbox()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var projectService = services.GetRequiredService<ProjectService>();
        var project = await projectService.CreateAsync("Huose", token);

        await using var context = database.CreateContext();
        var inbox = await context.Projects.SingleAsync(inbox => inbox.OwnerId == user.Id && inbox.IsInbox, token);

        await projectService.RenameAsync(project.Id, " House ", token);
        await projectService.RenameAsync(inbox.Id, "Not the inbox", token);

        (await projectService.GetAsync(project.Id, token))!.Name.Should().Be("House");
        (await projectService.GetAsync(inbox.Id, token)).Should().BeNull();
        (await context.Projects.AsNoTracking().SingleAsync(stored => stored.Id == inbox.Id, token)).Name.Should().Be("Inbox");
    }

[Fact]
    public async Task AColour_IsStoredAndTakenAwayAgain()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);

        await projectService.SetColourAsync(house.Id, Colour.Park, token);
        (await projectService.GetAsync(house.Id, token))!.Colour.Should().Be(Colour.Park);

        await projectService.SetColourAsync(house.Id, null, token);
        (await projectService.GetAsync(house.Id, token))!.Colour.Should().BeNull();
    }

    [Fact]
    public async Task DeletingAProject_SendsItsLonelyItemsBackToTheInbox_AndLeavesSharedOnesWhereTheyAre()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var projectService = services.GetRequiredService<ProjectService>();
        var itemService = services.GetRequiredService<ItemService>();
        var house = await projectService.CreateAsync("House", token);
        var garden = await projectService.CreateAsync("Garden", token);
        var lonely = await itemService.CaptureAsync("Paint the hall", house.Id, token);
        var shared = await itemService.CaptureAsync("Fix the fence", house.Id, token);
        await itemService.SetInProjectAsync(shared.Id, garden.Id, true, token);

        await projectService.DeleteAsync(house.Id, token);

        (await projectService.GetProjectsAsync(token)).Should().ContainSingle().Which.Id.Should().Be(garden.Id);
        (await itemService.GetInboxAsync(token)).Should().ContainSingle().Which.Id.Should().Be(lonely.Id);
        (await itemService.GetProjectItemsAsync(garden.Id, token)).Should().ContainSingle().Which.Id.Should().Be(shared.Id);
    }

    [Fact]
    public async Task TheInbox_IsNeverDeleted()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;

        await using var context = database.CreateContext();
        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == user.Id && project.IsInbox, token);

        await services.GetRequiredService<ProjectService>().DeleteAsync(inbox.Id, token);

        (await context.Projects.AnyAsync(project => project.Id == inbox.Id, token)).Should().BeTrue();
    }

    [Fact]
    public async Task TheBoard_HasTheInboxFirst_WithEachProjectsItems_DoneOnesLast()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var projectService = services.GetRequiredService<ProjectService>();
        var itemService = services.GetRequiredService<ItemService>();
        var house = await projectService.CreateAsync("House", token);
        var loose = await itemService.CaptureAsync("Loose end", token);
        var kept = await itemService.CaptureAsync("Paint the hall", house.Id, token);
        var finished = await itemService.CaptureAsync("Buy the paint", house.Id, token);
        var archived = await itemService.CaptureAsync("Old job", house.Id, token);
        await itemService.SetArchivedAsync(archived.Id, true, token);
        await itemService.SetDoneAsync(finished.Id, true, token);

        var board = await projectService.GetBoardAsync(null, token);

        board.Should().HaveCount(2);
        board[0].IsInbox.Should().BeTrue();
        board[0].Items.Should().ContainSingle().Which.Id.Should().Be(loose.Id);
        board[1].Id.Should().Be(house.Id);
        board[1].Items.Select(item => item.Id).Should().Equal(kept.Id, finished.Id);
    }

    [Fact]
    public async Task TheBoard_HasTheProjectsInTheUsersOrder_ANewOneLast_AndAMovedOneInTheOthersPlace()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var projectService = services.GetRequiredService<ProjectService>();
        var work = await projectService.CreateAsync("Work", token);
        var house = await projectService.CreateAsync("House", token);
        var allotment = await projectService.CreateAsync("Allotment", token);
        var garage = await projectService.CreateAsync("Garage", token);
        var changes = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => changes += change == DataChange.Projects ? 1 : 0;

        (await BoardAsync()).Should().Equal(work.Id, house.Id, allotment.Id, garage.Id);

        // Later: the one in the way and those between move one place back.
        await projectService.MoveAsync(work.Id, allotment.Id, token);
        (await BoardAsync()).Should().Equal(house.Id, allotment.Id, work.Id, garage.Id);

        // The list for the sidebar and the menus stays by name.
        (await projectService.GetProjectsAsync(token)).Select(project => project.Id).Should().Equal(allotment.Id, garage.Id, house.Id, work.Id);

        // Earlier, and past a project that was deleted in between.
        await projectService.DeleteAsync(allotment.Id, token);
        await projectService.MoveAsync(garage.Id, house.Id, token);
        (await BoardAsync()).Should().Equal(garage.Id, house.Id, work.Id);

        changes.Should().Be(3);

        async Task<List<int>> BoardAsync()
        {
            var board = await projectService.GetBoardAsync(null, token);
            board[0].IsInbox.Should().BeTrue();

            return board.Skip(1).Select(project => project.Id).ToList();
        }
    }

    [Fact]
    public async Task AMove_OfTheInbox_OntoTheInbox_OntoItself_OrOfAnotherUsersProject_ChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var (strangerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var strangerDisposal = strangerServices;
        var projectService = services.GetRequiredService<ProjectService>();
        var strangerProjects = strangerServices.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var work = await projectService.CreateAsync("Work", token);
        var foreign = await strangerProjects.CreateAsync("Somebody else's", token);
        var changes = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => changes += change == DataChange.Projects ? 1 : 0;

        await using var context = database.CreateContext();
        var inbox = await context.Projects.SingleAsync(project => project.OwnerId == user.Id && project.IsInbox, token);

        await projectService.MoveAsync(inbox.Id, work.Id, token);
        await projectService.MoveAsync(work.Id, inbox.Id, token);
        await projectService.MoveAsync(work.Id, work.Id, token);
        await projectService.MoveAsync(work.Id, foreign.Id, token);
        await projectService.MoveAsync(foreign.Id, house.Id, token);
        await strangerProjects.MoveAsync(work.Id, house.Id, token);

        var board = await projectService.GetBoardAsync(null, token);
        board.Select(project => project.Id).Should().Equal(inbox.Id, house.Id, work.Id);
        changes.Should().Be(0);
    }

    [Fact]
    public async Task AnotherUsersProject_IsNeitherSeenNorChanged()
    {
        var token = TestContext.Current.CancellationToken;
        var (ownerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var ownerDisposal = ownerServices;
        var (strangerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var strangerDisposal = strangerServices;
        var ownerProjects = ownerServices.GetRequiredService<ProjectService>();
        var strangerProjects = strangerServices.GetRequiredService<ProjectService>();
        var project = await ownerProjects.CreateAsync("Private", token);

        await strangerProjects.RenameAsync(project.Id, "Taken", token);
        await strangerProjects.DeleteAsync(project.Id, token);

        (await strangerProjects.GetAsync(project.Id, token)).Should().BeNull();
        (await strangerProjects.GetProjectsAsync(token)).Should().BeEmpty();
        (await ownerProjects.GetAsync(project.Id, token))!.Name.Should().Be("Private");
    }
}