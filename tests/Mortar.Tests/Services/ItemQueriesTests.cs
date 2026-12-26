namespace Mortar.Tests.Services;

public class ItemQueriesTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task TheInbox_ListsNewestFirst()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();

        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);

        var inbox = await itemQueries.GetInboxAsync(token);

        inbox.Select(item => item.Id).Should().Equal(second.Id, first.Id);
    }

    [Fact]
    public async Task DoneItems_AreListedBelowTheOpenOnes()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var third = await itemService.CaptureAsync("Third", token);
        await itemService.SetDoneAsync(third.Id, true, token);
        await itemService.SetDoneAsync(second.Id, true, token);

        var inbox = await itemQueries.GetInboxAsync(token);

        inbox.Select(item => item.Id).Should().Equal(first.Id, third.Id, second.Id);
    }

    [Fact]
    public async Task TheArchive_ListsTheLastArchivedFirst_DoneOrNot()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var monday = new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc);
        var first = await itemService.CaptureAsync("First", token);
        var second = await itemService.CaptureAsync("Second", token);
        var third = await itemService.CaptureAsync("Third", token);
        await itemService.SetDoneAsync(third.Id, true, token);

        // Put away in an order that is neither the one they were made in nor the open ones first.
        await ArchiveAsync(second.Id, monday);
        await ArchiveAsync(third.Id, monday.AddDays(1));
        await ArchiveAsync(first.Id, monday.AddDays(2));

        (await itemQueries.GetArchiveAsync(token)).Select(item => item.Id).Should().Equal(first.Id, third.Id, second.Id);

        // A row of the archive says the day its item was put away, and a row of another list has no such day.
        (await itemQueries.GetArchiveAsync(token)).Select(item => item.ArchivedAt).Should().Equal(monday.AddDays(2), monday.AddDays(1), monday);
        await itemService.CaptureAsync("Fourth", token);
        (await itemQueries.GetInboxAsync(token)).Should().ContainSingle().Which.ArchivedAt.Should().BeNull();

        // An item taken out and put away again counts from the second time.
        await itemService.SetArchivedAsync(second.Id, false, token);
        await ArchiveAsync(second.Id, monday.AddDays(3));

        (await itemQueries.GetArchiveAsync(token)).Select(item => item.Id).Should().Equal(second.Id, first.Id, third.Id);

        async Task ArchiveAsync(int itemId, DateTime day)
        {
            await using var thatDay = database.CreateServicesFor(user, new StandingClock(day));

            await thatDay.GetRequiredService<ItemService>().SetArchivedAsync(itemId, true, token);
        }
    }

    [Fact]
    public async Task ASearch_FindsEveryWord_InTheTitleOrTheBody_TheArchivedToo()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var inTitle = await itemService.CaptureAsync("Call the plumber about the boiler", token);
        var inBody = await itemService.CaptureAsync("Kitchen", token);
        await itemService.RewriteAsync(inBody, "Kitchen", "The PLUMBER said the boiler is fine.", token);
        var archived = await itemService.CaptureAsync("Boiler manual from the plumber", token);
        await itemService.SetArchivedAsync(archived.Id, true, token);
        await itemService.CaptureAsync("Call the plumber", token);
        await strangerServices.GetRequiredService<ItemService>().CaptureAsync("The plumber and the boiler", token);

        var found = await itemQueries.GetMatchingAsync("  boiler   plumb ", token);

        found.Select(item => item.Id).Should().Equal(archived.Id, inBody.Id, inTitle.Id);
        found.Should().OnlyContain(item => item.Projects.Count == 1);
    }

    [Fact]
    public async Task ASearch_TakesAWildcardAsItIsWritten_AndFindsNothingWithoutAWord()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var percent = await itemService.CaptureAsync("Save 20% on paint", token);
        var underscore = await itemService.CaptureAsync("Rename user_id", token);
        var bracket = await itemService.CaptureAsync("Tidy [draft] notes", token);
        await itemService.CaptureAsync("Plain", token);

        (await itemQueries.GetMatchingAsync("%", token)).Select(item => item.Id).Should().Equal(percent.Id);
        (await itemQueries.GetMatchingAsync("r_i", token)).Select(item => item.Id).Should().Equal(underscore.Id);
        (await itemQueries.GetMatchingAsync("[draft]", token)).Select(item => item.Id).Should().Equal(bracket.Id);
        (await itemQueries.GetMatchingAsync("   ", token)).Should().BeEmpty();
        (await itemQueries.GetMatchingAsync(null, token)).Should().BeEmpty();
    }

    [Fact]
    public async Task AFilter_FindsWhatItsPageShows_AndWordsNarrowIt()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Plot improvements", token);
        var label = await services.GetRequiredService<LabelService>().CreateAsync(project.Id, "To Do", Colour.Sky, token);

        var fence = await itemService.CaptureAsync("Mend the fence", project.Id, token);
        var gate = await itemService.CaptureAsync("Paint the gate", project.Id, token);
        var archived = await itemService.CaptureAsync("Paint the shed", project.Id, token);
        var inInbox = await itemService.CaptureAsync("Paint the hall", token);

        foreach (var item in new[] { fence, gate, archived })
        {
            await placementService.SetLabelAsync(item.Id, label.Id, true, token);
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

        async Task ShouldFindAsync(string text, params ItemSummary[] expected) =>
            (await itemQueries.GetMatchingAsync(text, token)).Select(item => item.Id).Should().Equal(expected.Select(item => item.Id), $"the search was \"{text}\"");
    }

    [Fact]
    public async Task OpenItems_AreCounted_WithoutTheDoneTheArchivedAndAnotherUsers()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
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

        (await itemQueries.GetOpenCountsAsync(token)).Should().BeEquivalentTo(new { Inbox = 4, Starred = 0, Archived = 0 });

        foreach (var item in new[] { open, starred, done, archived })
        {
            await placementService.SetLabelAsync(item.Id, idea.Id, true, token);
        }

        await itemService.SetStarredAsync(starred.Id, true, token);
        await itemService.SetStarredAsync(done.Id, true, token);
        await itemService.SetStarredAsync(inHouse.Id, true, token);
        await itemService.SetDoneAsync(done.Id, true, token);
        await itemService.SetArchivedAsync(archived.Id, true, token);

        var counts = await itemQueries.GetOpenCountsAsync(token);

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
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var garden = await services.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        var labels = await services.GetRequiredService<LabelService>().GetLabelsAsync(token);
        var shared = await itemService.CaptureAsync("In both", house.Id, token);
        var single = await itemService.CaptureAsync("In the garden", garden.Id, token);
        await placementService.SetInProjectAsync(shared.Id, garden.Id, true, token);

        await placementService.SetLabelAsync(shared.Id, labels.Single(label => label.ProjectId == house.Id && label.Name == "urgent").Id, true, token);
        await placementService.SetLabelAsync(shared.Id, labels.Single(label => label.ProjectId == garden.Id && label.Name == "urgent").Id, true, token);
        await placementService.SetLabelAsync(single.Id, labels.Single(label => label.ProjectId == garden.Id && label.Name == "urgent").Id, true, token);

        var counts = await itemQueries.GetOpenCountsAsync(token);

        counts.OfLabel("urgent").Should().Be(2);
        counts.OfProject(house.Id).Should().Be(1);
        counts.OfProject(garden.Id).Should().Be(2);
        counts.Inbox.Should().Be(0);
    }

    [Fact]
    public async Task AnItem_SaysTheReadersOwnStar_AndWhatTheReaderMayDo_InEachProjectAndToTheItem()
    {
        var token = TestContext.Current.CancellationToken;
        var (owner, ownerUser) = await database.CreateServicesForNewUserAsync(token);
        var (member, memberUser) = await database.CreateServicesForNewUserAsync(token);
        await using var ownerDisposal = owner;
        await using var memberDisposal = member;
        var ownerItems = owner.GetRequiredService<ItemService>();
        var ownerPlacements = owner.GetRequiredService<ItemPlacementService>();
        var projectService = owner.GetRequiredService<ProjectService>();
        var looked = await projectService.CreateAsync("Looked at", token);
        var edited = await projectService.CreateAsync("Edited", token);
        var membersOwn = await member.GetRequiredService<ProjectService>().CreateAsync("The member's own", token);
        await database.AddMemberAsync(looked.Id, memberUser.Id, ProjectRole.Viewer, token);
        await database.AddMemberAsync(edited.Id, memberUser.Id, ProjectRole.Editor, token);

        // One item the member only looks at, and one that an edited project holds too. The owner starred the second.
        var gutter = await ownerItems.CaptureAsync("Fix the gutter", looked.Id, token);
        var paint = await ownerItems.CaptureAsync("Buy white paint", looked.Id, token);
        await ownerPlacements.SetInProjectAsync(paint.Id, edited.Id, true, token);
        await ownerItems.SetStarredAsync(paint.Id, true, token);

        var forOwner = await owner.GetRequiredService<ItemQueries>().GetAsync(paint.Id, token);
        var forMember = await member.GetRequiredService<ItemQueries>().GetProjectItemsAsync(looked.Id, token);

        // The star is the owner's own, and the owner may do everything.
        forOwner!.IsStarred.Should().BeTrue();
        forOwner.CanChange.Should().BeTrue();
        forOwner.OwnerId.Should().Be(ownerUser.Id);
        forOwner.Projects.Should().HaveCount(2).And.OnlyContain(project => project.Role == ProjectRole.Owner && project.CanEdit);

        // The member has no star on either, and may change the one that an edited project holds, on whatever page it is listed.
        forMember.Select(item => (item.Title, item.IsStarred, item.CanChange)).Should().Equal(("Buy white paint", false, true), ("Fix the gutter", false, false));

        var paintForMember = forMember.Single(item => item.Id == paint.Id);
        var gutterForMember = forMember.Single(item => item.Id == gutter.Id);

        // What the member is in each project is said for each, apart from what the member may do to the item.
        paintForMember.Projects.Select(project => (project.Name, project.Role, project.CanEdit)).Should().BeEquivalentTo(new[] { ("Looked at", ProjectRole.Viewer, false), ("Edited", ProjectRole.Editor, true) });
        gutterForMember.Projects.Should().ContainSingle().Which.Role.Should().Be(ProjectRole.Viewer);

        // An item goes to a project its owner has and the reader may change: not to one that is only looked at, and not to the member's own.
        paintForMember.Projects.Single(project => project.Id == edited.Id).CanHold(gutterForMember).Should().BeTrue();
        paintForMember.Projects.Single(project => project.Id == looked.Id).CanHold(gutterForMember).Should().BeFalse();
        membersOwn.CanHold(gutterForMember).Should().BeFalse();
    }

    [Fact]
    public async Task AnItemsLabels_ComeByName_EachWithItsProject()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();
        var labelService = services.GetRequiredService<LabelService>();
        var house = await services.GetRequiredService<ProjectService>().CreateAsync("House", token);
        var item = await itemService.CaptureAsync("Fix the gutter", house.Id, token);

        foreach (var name in new[] { "Zinc", "apple", "Mango" })
        {
            var label = await labelService.CreateAsync(house.Id, name, Colour.Sky, token);
            await placementService.SetLabelAsync(item.Id, label.Id, true, token);
        }

        var listed = (await services.GetRequiredService<ItemQueries>().GetProjectItemsAsync(house.Id, token)).Should().ContainSingle().Subject;

        listed.Labels.Select(label => label.Name).Should().Equal("apple", "Mango", "Zinc");
        listed.Labels.Should().OnlyContain(label => label.ProjectId == house.Id && label.Colour == Colour.Sky);
    }

    [Fact]
    public async Task ACapturedItem_ComesBackAsTheCapturerSeesIt()
    {
        var token = TestContext.Current.CancellationToken;
        var (owner, ownerUser) = await database.CreateServicesForNewUserAsync(token);
        var (member, memberUser) = await database.CreateServicesForNewUserAsync(token);
        await using var ownerDisposal = owner;
        await using var memberDisposal = member;
        var shared = await owner.GetRequiredService<ProjectService>().CreateAsync("Shared", token);
        await database.AddMemberAsync(shared.Id, memberUser.Id, ProjectRole.Editor, token);

        var inInbox = await owner.GetRequiredService<ItemService>().CaptureAsync("Sort the post: - letters - parcels", token);
        var byMember = await member.GetRequiredService<ItemService>().CaptureAsync("Bring the ladder", shared.Id, token);

        inInbox.Should().Match<ItemSummary>(item => item.Title == "Sort the post" && item.Body == "- letters\n- parcels" && item.OwnerId == ownerUser.Id && item.CanChange && !item.IsStarred && !item.IsDone);
        inInbox.Projects.Should().ContainSingle().Which.Should().Match<ProjectSummary>(project => project.IsInbox && project.Role == ProjectRole.Owner);

        // What a member adds to a shared project is its owner's, and the member is an editor of the project it is in.
        byMember.OwnerId.Should().Be(ownerUser.Id);
        byMember.CanChange.Should().BeTrue();
        byMember.Projects.Should().ContainSingle().Which.Should().Match<ProjectSummary>(project => project.Id == shared.Id && project.Role == ProjectRole.Editor);
    }
}