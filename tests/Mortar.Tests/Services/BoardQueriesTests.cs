namespace Mortar.Tests.Services;

/// <summary>
/// The cards page as it is read: the cards, the ids of the items on each, and every item once. What a member
/// sees of it is in <see cref="SharingTests"/>, and where the cards go in <see cref="CardArrangementServiceTests"/>.
/// </summary>
public class BoardQueriesTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task TheBoard_HasTheInboxFirst_WithEachProjectsItems_DoneOnesLast()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var loose = await itemService.CaptureAsync("Loose end", token);
        var kept = await itemService.CaptureAsync("Paint the hall", house.Id, token);
        var finished = await itemService.CaptureAsync("Buy the paint", house.Id, token);
        var archived = await itemService.CaptureAsync("Old job", house.Id, token);
        await itemService.SetArchivedAsync(archived.Id, true, token);
        await itemService.SetDoneAsync(finished.Id, true, token);

        var board = await services.GetRequiredService<BoardQueries>().GetAsync(null, token);

        board.Cards.Should().HaveCount(2);
        board.Cards[0].Should().Match<BoardCard>(card => card.IsInbox && card.Role == ProjectRole.Owner && card.CanEdit);
        board.Cards[0].ItemIds.Should().Equal(loose.Id);
        board.Cards[1].Should().Match<BoardCard>(card => card.ProjectId == house.Id && card.Name == "House" && !card.IsInbox && card.CanEdit);
        board.Cards[1].ItemIds.Should().Equal(kept.Id, finished.Id);
        board.ItemsOn(board.Cards[1]).Should().BeEquivalentTo([new BoardItem(kept.Id, "Paint the hall", "", false, true), new BoardItem(finished.Id, "Buy the paint", "", true, true)], options => options.WithStrictOrdering());
        board.Find(archived.Id).Should().BeNull();
    }

    [Fact]
    public async Task TheBoard_HasEachItemsLabels()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var urgent = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.ProjectId == house.Id && label.Name == "urgent");
        var labelled = await itemService.CaptureAsync("Fix the gutter", house.Id, token);
        var plain = await itemService.CaptureAsync("Paint the fence", house.Id, token);
        await placementService.SetLabelAsync(labelled.Id, urgent.Id, true, token);

        var board = await services.GetRequiredService<BoardQueries>().GetAsync(null, token);

        var card = board.Cards.Single(card => card.ProjectId == house.Id);
        board.ItemsOn(card).Select(item => item.Title).Should().Equal("Paint the fence", "Fix the gutter");
        card.LabelsOf(labelled.Id).Should().Equal(new ItemLabel(urgent.Id, urgent.ProjectId, "urgent", Colour.Ivy));
        card.LabelsOf(plain.Id).Should().BeEmpty();
    }

    [Fact]
    public async Task AnItemOfTwoProjects_IsOnTheBoardOnce_OnBothCards_WithEachCardsOwnLabel()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var labelService = services.GetRequiredService<LabelService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var shopping = await projectService.CreateAsync("Shopping", token);
        var homeDiy = await projectService.CreateAsync("Home DIY", token);
        var labels = await labelService.GetLabelsAsync(token);
        var blue = labels.Single(label => label.ProjectId == shopping.Id && label.Name == "urgent");
        var red = labels.Single(label => label.ProjectId == homeDiy.Id && label.Name == "urgent");
        await labelService.SetColourAsync(blue.Id, Colour.River, token);
        var paint = await itemService.CaptureAsync("Buy white paint", shopping.Id, token);
        await placementService.SetInProjectAsync(paint.Id, homeDiy.Id, true, token);
        await placementService.SetLabelAsync(paint.Id, blue.Id, true, token);
        await placementService.SetLabelAsync(paint.Id, red.Id, true, token);
        var queries = services.GetRequiredService<BoardQueries>();

        var board = await queries.GetAsync(null, token);
        var (shoppingCard, homeDiyCard) = (board.Cards[1], board.Cards[2]);

        shoppingCard.ItemIds.Should().Equal(paint.Id);
        homeDiyCard.ItemIds.Should().Equal(paint.Id);
        board.ItemsOn(shoppingCard).Single().Should().BeSameAs(board.ItemsOn(homeDiyCard).Single());
        shoppingCard.LabelsOf(paint.Id).Should().Equal(new ItemLabel(blue.Id, blue.ProjectId, "urgent", Colour.River));
        homeDiyCard.LabelsOf(paint.Id).Should().Equal(new ItemLabel(red.Id, red.ProjectId, "urgent", Colour.Ivy));

        // The paint counts once under "urgent" while it is open, and not at all once it is ticked.
        (await itemQueries.GetOpenCountsAsync(token)).OfLabel("urgent").Should().Be(1);

        var ticked = await itemService.SetDoneAsync(paint.Id, true, token);
        board.Apply(ticked).Should().BeTrue();

        (await itemQueries.GetOpenCountsAsync(token)).OfLabel("urgent").Should().Be(0);
        board.ItemsOn(shoppingCard).Single().IsDone.Should().BeTrue();
        board.ItemsOn(homeDiyCard).Single().IsDone.Should().BeTrue();

        // What the page holds after the tick is what the next load gives.
        (await queries.GetAsync(null, token)).Find(paint.Id).Should().BeEquivalentTo(board.Find(paint.Id));
    }

    [Fact]
    public async Task TheBoard_HasTheProjectsInTheOrderTheyWereMade_TheInboxFirst_AndTheListForTheSidebarByName()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var projectService = services.GetRequiredService<ProjectService>();
        var work = await projectService.CreateAsync("Work", token);
        var house = await projectService.CreateAsync("House", token);
        var allotment = await projectService.CreateAsync("Allotment", token);
        var garage = await projectService.CreateAsync("Garage", token);

        // Where the cards go once the user moved one is in CardArrangementServiceTests.
        (await BoardAsync()).Should().Equal(work.Id, house.Id, allotment.Id, garage.Id);

        // The list for the sidebar and the menus is by name.
        (await projectService.GetProjectsAsync(token)).Select(project => project.Id).Should().Equal(allotment.Id, garage.Id, house.Id, work.Id);

        // A project that is deleted leaves the others in their order.
        await projectService.DeleteAsync(house.Id, token);
        (await BoardAsync()).Should().Equal(work.Id, allotment.Id, garage.Id);

        async Task<List<int>> BoardAsync()
        {
            var board = await services.GetRequiredService<BoardQueries>().GetAsync(null, token);
            board.Cards[0].IsInbox.Should().BeTrue();
            board.HasArrangements.Should().BeFalse();

            return board.Cards.Skip(1).Select(card => card.ProjectId).ToList();
        }
    }
}