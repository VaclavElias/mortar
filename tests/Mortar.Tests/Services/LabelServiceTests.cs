namespace Mortar.Tests.Services;

public class LabelServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ALabel_IsCreatedInAProjectOrInTheInbox_WithItsNameTrimmed()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);

        var quote = await labelService.CreateAsync(house.Id, "  quote  ", Colour.Brick, token);
        var later = await labelService.CreateAsync(null, "later", Colour.Slate, token);

        var labels = await labelService.GetLabelsAsync(token);

        labels.Single(label => label.Id == quote.Id).Should().Match<Label>(label => label.Name == "quote" && label.Colour == Colour.Brick && label.ProjectId == house.Id);
        labels.Single(label => label.Id == later.Id).Project!.IsInbox.Should().BeTrue();
        labels.Select(label => label.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task ANameTheProjectHas_IsNotCreatedTwice_AndRefusedOnRename()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);

        var quote = await labelService.CreateAsync(house.Id, "quote", Colour.Brick, token);
        var again = await labelService.CreateAsync(house.Id, "quote", Colour.Sky, token);
        var isRenamed = await labelService.RenameAsync(quote.Id, "urgent", token);

        again.Id.Should().Be(quote.Id);
        again.Colour.Should().Be(Colour.Brick);
        isRenamed.Should().BeFalse();
        (await labelService.GetLabelsAsync(token)).Should().ContainSingle(label => label.Id == quote.Id && label.Name == "quote");
    }

    [Fact]
    public async Task ALabel_IsRenamedRecolouredAndDeleted_AndComesOffItsItems()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var labelService = services.GetRequiredService<LabelService>();
        var itemService = services.GetRequiredService<ItemService>();
        var changes = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => changes += change == DataChange.Labels ? 1 : 0;

        var label = await labelService.CreateAsync(null, "later", Colour.Slate, token);
        var item = await itemService.CaptureAsync("Renew the car insurance", token);
        await itemService.SetLabelAsync(item.Id, label.Id, true, token);

        var isRenamed = await labelService.RenameAsync(label.Id, "  much later ", token);
        await labelService.SetColourAsync(label.Id, Colour.Park, token);

        isRenamed.Should().BeTrue();
        (await labelService.GetLabelsAsync(token)).Should().ContainSingle(stored => stored.Id == label.Id && stored.Name == "much later" && stored.Colour == Colour.Park);
        (await itemService.GetInboxAsync(token)).Single().Labels.Should().ContainSingle(stored => stored.Name == "much later");

        await labelService.DeleteAsync(label.Id, token);

        (await labelService.GetLabelsAsync(token)).Should().NotContain(stored => stored.Id == label.Id);
        (await itemService.GetInboxAsync(token)).Single().Labels.Should().BeEmpty();
        changes.Should().Be(4);
    }

    [Fact]
    public async Task Names_AreListedOnce_WithTheColourTheirLabelsShare()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        await labelService.CreateAsync(house.Id, "quote", Colour.Brick, token);
        var houseIdea = (await labelService.GetLabelsAsync(token)).Single(label => label.ProjectId == house.Id && label.Name == "idea");
        await labelService.SetColourAsync(houseIdea.Id, Colour.Park, token);

        var names = await labelService.GetNamesAsync(token);

        // "idea" is sky blue in the inbox and green in the house, so it has no colour of its own.
        names.Should().Equal(
            new LabelName("idea", null),
            new LabelName("quote", Colour.Brick),
            new LabelName("someday", Colour.Slate),
            new LabelName("urgent", Colour.Ivy),
            new LabelName("waiting", Colour.Plane));
    }

    [Fact]
    public async Task AnotherUsersLabel_IsNeitherSeenNorChanged()
    {
        var token = TestContext.Current.CancellationToken;
        var (ownerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var ownerDisposal = ownerServices;
        var (otherServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var otherDisposal = otherServices;
        var ownerLabels = ownerServices.GetRequiredService<LabelService>();
        var otherLabels = otherServices.GetRequiredService<LabelService>();
        var house = await ownerServices.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var quote = await ownerLabels.CreateAsync(house.Id, "quote", Colour.Brick, token);

        await otherLabels.RenameAsync(quote.Id, "taken", token);
        await otherLabels.SetColourAsync(quote.Id, Colour.Sky, token);
        await otherLabels.DeleteAsync(quote.Id, token);
        var act = () => otherLabels.CreateAsync(house.Id, "mine now", Colour.Sky, token);

        await act.Should().ThrowAsync<InvalidOperationException>();
        (await otherLabels.GetLabelsAsync(token)).Should().NotContain(label => label.ProjectId == house.Id);
        (await ownerLabels.GetLabelsAsync(token)).Should().ContainSingle(label => label.Id == quote.Id && label.Name == "quote" && label.Colour == Colour.Brick);
    }

    [Fact]
    public async Task ALabel_GoesOnlyOnAnItemOfItsOwnProject_AndComesOffWhenTheItemLeaves()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var labelService = services.GetRequiredService<LabelService>();
        var itemService = services.GetRequiredService<ItemService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var work = await projectService.CreateAsync("Work", token);
        var labels = await labelService.GetLabelsAsync(token);
        var houseUrgent = labels.Single(label => label.ProjectId == house.Id && label.Name == "urgent");
        var workUrgent = labels.Single(label => label.ProjectId == work.Id && label.Name == "urgent");
        var inboxIdea = labels.Single(label => label.Project!.IsInbox && label.Name == "idea");
        var item = await itemService.CaptureAsync("Fix the gutter", token);

        await itemService.SetLabelAsync(item.Id, inboxIdea.Id, true, token);
        await itemService.SetLabelAsync(item.Id, houseUrgent.Id, true, token);

        (await itemService.GetInboxAsync(token)).Single().Labels.Select(label => label.Id).Should().Equal(inboxIdea.Id);

        // Into the house: the inbox's label stays behind, and the house's can go on.
        await itemService.SetInProjectAsync(item.Id, house.Id, true, token);
        await itemService.SetLabelAsync(item.Id, houseUrgent.Id, true, token);
        await itemService.SetLabelAsync(item.Id, workUrgent.Id, true, token);

        (await itemService.GetProjectItemsAsync(house.Id, token)).Single().Labels.Select(label => label.Id).Should().Equal(houseUrgent.Id);
        (await itemService.GetByLabelAsync("urgent", token)).Should().ContainSingle(listed => listed.Id == item.Id);
        (await itemService.GetByLabelAsync("idea", token)).Should().BeEmpty();

        await itemService.MoveToProjectAsync(item.Id, house.Id, work.Id, token);

        (await itemService.GetProjectItemsAsync(work.Id, token)).Single().Labels.Should().BeEmpty();

        await itemService.SetLabelAsync(item.Id, workUrgent.Id, true, token);
        await itemService.SetLabelAsync(item.Id, workUrgent.Id, false, token);

        (await itemService.GetByLabelAsync("urgent", token)).Should().BeEmpty();
    }

    [Fact]
    public async Task TheBoard_HasEachItemsLabels()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var itemService = services.GetRequiredService<ItemService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var urgent = (await services.GetRequiredService<LabelService>().GetLabelsAsync(token)).Single(label => label.ProjectId == house.Id && label.Name == "urgent");
        var labelled = await itemService.CaptureAsync("Fix the gutter", house.Id, token);
        await itemService.CaptureAsync("Paint the fence", house.Id, token);
        await itemService.SetLabelAsync(labelled.Id, urgent.Id, true, token);

        var board = await projectService.GetBoardAsync(null, token);

        var items = board.Single(project => project.Id == house.Id).Items;
        items.Select(item => item.Title).Should().Equal("Paint the fence", "Fix the gutter");
        items.Single(item => item.Id == labelled.Id).Labels.Should().ContainSingle(label => label.Id == urgent.Id && label.Colour == Colour.Ivy);
        items.Single(item => item.Id != labelled.Id).Labels.Should().BeEmpty();
    }
}