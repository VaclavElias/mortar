namespace Mortar.Tests.Services;

public class AccountServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task DeletingTheData_LeavesTheAccount_AnEmptyInboxWithTheDefaultLabels_AndTheSettings()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var viewService = services.GetRequiredService<ViewService>();
        var settingsService = services.GetRequiredService<UserSettingsService>();
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var view = await viewService.CreateAsync("Outside", token);
        var inboxItem = await itemService.CaptureAsync("Sort the post", token);
        await itemService.CaptureAsync("Plant bulbs", garden.Id, token);
        await itemService.SetStarredAsync(inboxItem.Id, true, token);
        await services.GetRequiredService<LabelService>().CreateAsync(null, "later", Colour.Sky, token);
        await services.GetRequiredService<SharingService>().InviteAsync(garden.Id, ProjectRole.Viewer, token);
        await settingsService.SetPrimaryColourAsync(Colour.Park, token);
        await settingsService.SetCardsViewAsync(view.Id, token);

        // Where the user put the cards, of all of them and of the view.
        await viewService.SetProjectAsync(view.Id, garden.Id, true, token);
        await services.GetRequiredService<CardArrangementService>().MoveToEndAsync(new ArrangementKey(null, 2), garden.Id, 0, token);
        await services.GetRequiredService<CardArrangementService>().MoveToEndAsync(new ArrangementKey(view.Id, 2), garden.Id, 0, token);
        (await ArrangementsOfAsync(user.Id, token)).Should().Be(2);

        await services.GetRequiredService<AccountService>().DeleteDataAsync(token);

        (await ArrangementsOfAsync(user.Id, token)).Should().Be(0);
        (await services.GetRequiredService<BoardQueries>().GetAsync(null, token)).Should().Match<Board>(board => board.Cards.Count == 1 && !board.HasArrangements);
        (await services.GetRequiredService<UserService>().ExistsAsync(user.Id, token)).Should().BeTrue();
        (await itemQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await itemQueries.GetArchiveAsync(token)).Should().BeEmpty();
        (await services.GetRequiredService<ProjectService>().GetProjectsAsync(token)).Should().BeEmpty();
        (await viewService.GetViewsAsync(token)).Should().BeEmpty();
        (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Select(label => label.Name).Should().BeEquivalentTo("urgent", "waiting", "idea", "someday");
        (await settingsService.GetAsync(token)).Should().BeEquivalentTo(new { PrimaryColour = Colour.Park, CardsViewId = (int?)null });

        // The inbox still takes an item, so the account works as a new one does.
        await itemService.CaptureAsync("Start again", token);
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle();
    }

    [Fact]
    public async Task DeletingTheData_LeavesOtherPeoplesData_AndTheUsersPlaceInTheirProjects()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var (friendServices, friend) = await database.CreateServicesForNewUserAsync(token);
        await using var friendDisposal = friendServices;
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var friendItems = friendServices.GetRequiredService<ItemService>();
        var friendQueries = friendServices.GetRequiredService<ItemQueries>();
        var allotment = await friendServices.GetRequiredService<ProjectService>().CreateAsync("Allotment", token);
        var shared = await services.GetRequiredService<ProjectService>().CreateAsync("Shared by the user", token);
        await database.AddMemberAsync(allotment.Id, user.Id, ProjectRole.Editor, token);
        await database.AddMemberAsync(shared.Id, friend.Id, ProjectRole.Editor, token);
        var friendsOwn = await friendItems.CaptureAsync("The friend's own", token);
        var added = await itemService.CaptureAsync("Added by the user", allotment.Id, token);
        await itemService.SetStarredAsync(added.Id, true, token);
        await friendItems.CaptureAsync("Added by the friend", shared.Id, token);
        await friendServices.GetRequiredService<CardArrangementService>().MoveToEndAsync(new ArrangementKey(null, 2), allotment.Id, 0, token);

        await services.GetRequiredService<AccountService>().DeleteDataAsync(token);

        // The friend's arrangement stays, and shows the friend's cards without the project that is gone.
        (await ArrangementsOfAsync(friend.Id, token)).Should().Be(1);
        (await friendServices.GetRequiredService<BoardQueries>().GetAsync(null, token)).ColumnsFor(2).Select(column => column.Count).Should().Equal(2, 0);
        (await friendQueries.GetInboxAsync(token)).Should().ContainSingle(item => item.Id == friendsOwn.Id);
        (await friendQueries.GetProjectItemsAsync(allotment.Id, token)).Should().ContainSingle(item => item.Id == added.Id);
        (await friendServices.GetRequiredService<ProjectService>().GetProjectsAsync(token)).Should().ContainSingle(project => project.Id == allotment.Id);
        (await services.GetRequiredService<ProjectService>().GetProjectsAsync(token)).Should().ContainSingle(project => project.Id == allotment.Id);
        (await itemQueries.GetProjectItemsAsync(allotment.Id, token)).Should().ContainSingle(item => item.Id == added.Id && !item.IsStarred);
    }

    [Fact]
    public async Task DeletingTheAccount_TakesTheUserAndEverythingOfTheirs_AndLeavesWhatTheyAddedToOthers()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var (friendServices, friend) = await database.CreateServicesForNewUserAsync(token);
        await using var friendDisposal = friendServices;
        var itemService = services.GetRequiredService<ItemService>();
        var friendItems = friendServices.GetRequiredService<ItemService>();
        var friendQueries = friendServices.GetRequiredService<ItemQueries>();
        var allotment = await friendServices.GetRequiredService<ProjectService>().CreateAsync("Allotment", token);
        var shared = await services.GetRequiredService<ProjectService>().CreateAsync("Shared by the user", token);
        await database.AddMemberAsync(allotment.Id, user.Id, ProjectRole.Editor, token);
        await database.AddMemberAsync(shared.Id, friend.Id, ProjectRole.Editor, token);
        await itemService.CaptureAsync("Sort the post", token);
        await services.GetRequiredService<ViewService>().CreateAsync("Outside", token);
        var added = await itemService.CaptureAsync("Added by the user", allotment.Id, token);
        await friendItems.SetStarredAsync(added.Id, true, token);
        await services.GetRequiredService<CardArrangementService>().MoveToEndAsync(new ArrangementKey(null, 2), shared.Id, 0, token);
        (await ArrangementsOfAsync(user.Id, token)).Should().Be(1);

        var isDeleted = await services.GetRequiredService<AccountService>().DeleteAccountAsync(token);

        isDeleted.Should().BeTrue();
        (await friendServices.GetRequiredService<UserService>().ExistsAsync(user.Id, token)).Should().BeFalse();
        (await friendServices.GetRequiredService<UserService>().ExistsAsync(friend.Id, token)).Should().BeTrue();
        (await friendServices.GetRequiredService<ProjectService>().GetProjectsAsync(token)).Should().ContainSingle(project => project.Id == allotment.Id);
        (await friendServices.GetRequiredService<SharingService>().GetSharingAsync(allotment.Id, token))!.Members.Should().BeEmpty();

        var kept = await friendQueries.GetAsync(added.Id, token);
        kept.Should().NotBeNull();
        kept.IsStarred.Should().BeTrue();

        await using var context = database.CreateContext();

        // What the user added to the friend's project says its owner added it now.
        (await context.Items.Where(item => item.Id == added.Id).Select(item => item.CreatedById).SingleAsync(token)).Should().Be(friend.Id);
        (await context.Items.AnyAsync(item => item.OwnerId == user.Id, token)).Should().BeFalse();
        (await context.Projects.AnyAsync(project => project.OwnerId == user.Id, token)).Should().BeFalse();
        (await context.Views.AnyAsync(view => view.OwnerId == user.Id, token)).Should().BeFalse();
        (await context.UserLogins.AnyAsync(login => login.UserId == user.Id, token)).Should().BeFalse();
        (await context.CardArrangements.AnyAsync(arrangement => arrangement.UserId == user.Id, token)).Should().BeFalse();
    }

    [Fact]
    public async Task AReadOnlyUser_KeepsTheAccount()
    {
        var token = TestContext.Current.CancellationToken;
        var (ordinary, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = ordinary;
        await using var readOnly = database.CreateServicesFor(user, isReadOnly: true);

        var isDeleted = await readOnly.GetRequiredService<AccountService>().DeleteAccountAsync(token);

        isDeleted.Should().BeFalse();
        (await ordinary.GetRequiredService<UserService>().ExistsAsync(user.Id, token)).Should().BeTrue();
    }

    // How many arrangements of the cards are stored for a user.
    private async Task<int> ArrangementsOfAsync(int userId, CancellationToken token)
    {
        await using var context = database.CreateContext();

        return await context.CardArrangements.CountAsync(arrangement => arrangement.UserId == userId, token);
    }
}