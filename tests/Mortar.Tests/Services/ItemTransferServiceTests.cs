namespace Mortar.Tests.Services;

public class ItemTransferServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private const string RichTitle = "Plant \"bulbs\", then water";
    private const string RichNotes = "- tulips\n- crocuses\n\n=not a formula";

    [Fact]
    public async Task AnExport_ImportedByAnotherUser_GivesTheSameItems()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var other = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House, inside", token);
        var plain = await itemService.CaptureAsync("Sort the post", token);
        var rich = await itemService.CaptureAsync("To be renamed", garden.Id, token);
        await itemService.RewriteAsync(rich, RichTitle, RichNotes, token);
        await placementService.SetInProjectAsync(rich.Id, house.Id, true, token);
        await placementService.AddLabelByNameAsync(rich.Id, "urgent", Colour.Ivy, garden.Id, token);
        await placementService.AddLabelByNameAsync(rich.Id, "spring", Colour.Park, garden.Id, token);
        await itemService.SetStarredAsync(rich.Id, true, token);
        await itemService.SetDoneAsync(plain.Id, true, token);
        await itemService.SetArchivedAsync(plain.Id, true, token);

        var csv = await services.GetRequiredService<ItemTransferService>().GetCsvAsync(token);
        var result = await other.GetRequiredService<ItemTransferService>().ImportAsync(csv, token);

        result.Should().BeEquivalentTo(new { Items = 2, Projects = 2 });
        result.Problems.Should().BeEmpty();

        var otherQueries = other.GetRequiredService<ItemQueries>();
        var archived = (await otherQueries.GetArchiveAsync(token)).Should().ContainSingle().Which;
        archived.Should().BeEquivalentTo(new { Title = "Sort the post", Body = "", IsDone = true, IsArchived = true, IsStarred = false });
        archived.Projects.Should().ContainSingle(project => project.IsInbox);

        var projects = await other.GetRequiredService<ProjectService>().GetProjectsAsync(token);
        projects.Select(project => project.Name).Should().BeEquivalentTo("Garden", "House, inside");

        var newGarden = projects.Single(project => project.Name == "Garden");
        var imported = (await otherQueries.GetProjectItemsAsync(newGarden.Id, token)).Should().ContainSingle().Which;
        imported.Should().BeEquivalentTo(new { Title = RichTitle, Body = RichNotes, IsDone = false, IsStarred = true });
        imported.CreatedAt.Should().BeCloseTo(rich.CreatedAt, TimeSpan.FromSeconds(1));
        imported.Projects.Select(project => project.Name).Should().BeEquivalentTo("Garden", "House, inside");
        imported.Labels.Select(label => label.Name).Should().BeEquivalentTo("spring", "urgent");
    }

    [Fact]
    public async Task AnExport_LeavesOutWhatOthersShareWithTheUser()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        await using var friend = await database.SignInNewUserAsync(token);
        var allotment = await friend.GetRequiredService<ProjectService>().CreateAsync("Allotment", token);
        await database.AddMemberAsync(allotment.Id, user.Id, ProjectRole.Editor, token);
        await services.GetRequiredService<ItemService>().CaptureAsync("Added to the friend's project", allotment.Id, token);
        await services.GetRequiredService<ItemService>().CaptureAsync("My own", token);

        var csv = await services.GetRequiredService<ItemTransferService>().GetCsvAsync(token);

        csv.Should().Contain("My own").And.NotContain("Added to the friend's project");
    }

    [Fact]
    public async Task AnImport_NeedsOnlyTheTitle_UsesTheProjectsThatAreThere_AndNamesTheRowsItLeftOut()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var tooLong = new string('x', Item.TitleMaxLength + 1);
        var csv = $"projects,TITLE,Unknown,Done\ngarden,Weed the beds,ignored,x\n,,no title,\n,{tooLong},,\nGARDEN; Shed,Paint the door,,\n,To the inbox,,\n";

        var result = await services.GetRequiredService<ItemTransferService>().ImportAsync(csv, token);

        result.Should().BeEquivalentTo(new { Items = 3, Projects = 1 });
        result.Problems.Should().BeEquivalentTo("Row 3: it has no title.", $"Row 4: its title is longer than {Item.TitleMaxLength} characters.");

        var itemQueries = services.GetRequiredService<ItemQueries>();
        (await itemQueries.GetProjectItemsAsync(garden.Id, token)).Select(item => (item.Title, item.IsDone)).Should().BeEquivalentTo([("Weed the beds", true), ("Paint the door", false)]);
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle(item => item.Title == "To the inbox");
        (await services.GetRequiredService<ProjectService>().GetProjectsAsync(token)).Select(project => project.Name).Should().BeEquivalentTo("Garden", "Shed");
    }

    [Theory]
    [InlineData("", "The file is empty.")]
    [InlineData("Name,Notes\nSomething,else", "The file has no Title column. Export your items to see the format.")]
    public async Task AFileThatIsNoExport_IsRefusedWhole(string csv, string problem)
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);

        var result = await services.GetRequiredService<ItemTransferService>().ImportAsync(csv, token);

        result.Items.Should().Be(0);
        result.Problems.Should().ContainSingle().Which.Should().Be(problem);
        (await services.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AFileWithTooManyRows_IsRefusedWhole()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var csv = "Title\n" + string.Join('\n', Enumerable.Range(0, ItemTransferService.MaxRows + 1).Select(number => $"Item {number}"));

        var result = await services.GetRequiredService<ItemTransferService>().ImportAsync(csv, token);

        result.Items.Should().Be(0);
        result.Problems.Should().ContainSingle().Which.Should().StartWith($"The file has {ItemTransferService.MaxRows + 1} rows");
    }
}