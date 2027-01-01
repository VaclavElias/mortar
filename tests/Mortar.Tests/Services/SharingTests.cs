namespace Mortar.Tests.Services;

/// <summary>
/// A project shared with a second user: what a member sees, what an editor may change and a viewer may not,
/// and what stays the owner's. The member is added in the database, a shortcut past the invitation, which
/// <see cref="SharingServiceTests"/> holds.
/// </summary>
public class SharingTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task AMember_SeesTheSharedProject_AndNotTheOwnersOthers()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var projectService = sharing.Member.GetRequiredService<ProjectService>();

        var projects = await projectService.GetProjectsAsync(token);
        var board = await sharing.Member.GetRequiredService<BoardQueries>().GetAsync(null, token);

        projects.Should().ContainSingle().Which.Should().Match<ProjectSummary>(project => project.Id == sharing.SharedId && project.Role == ProjectRole.Viewer && !project.CanEdit);
        board.Cards.Select(card => card.ProjectId).Should().Contain(sharing.SharedId).And.NotContain(sharing.PrivateId);
        board.Cards.Single(card => card.ProjectId == sharing.SharedId).Should().Match<BoardCard>(card => card.Name == "Shared" && card.Role == ProjectRole.Viewer && !card.CanEdit);
        (await projectService.GetAsync(sharing.SharedId, token)).Should().NotBeNull();
        (await projectService.GetAsync(sharing.PrivateId, token)).Should().BeNull();
        (await sharing.Owner.GetRequiredService<ProjectService>().GetAsync(sharing.SharedId, token))!.Role.Should().Be(ProjectRole.Owner);
    }

    [Fact]
    public async Task AMember_SeesASharedItem_WithoutTheOwnersOtherProjectsAndLabels()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerPlacements = sharing.Owner.GetRequiredService<ItemPlacementService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var ownerLabels = sharing.Owner.GetRequiredService<LabelService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();

        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerPlacements.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);
        var open = await ownerLabels.CreateAsync(sharing.SharedId, "open-secret", Colour.Sky, token);
        var secret = await ownerLabels.CreateAsync(sharing.PrivateId, "secret", Colour.Ivy, token);
        await ownerPlacements.SetLabelAsync(item.Id, open.Id, true, token);
        await ownerPlacements.SetLabelAsync(item.Id, secret.Id, true, token);
        var inInbox = await ownerItems.CaptureAsync("The owner's own", token);

        var listed = (await memberQueries.GetProjectItemsAsync(sharing.SharedId, token)).Should().ContainSingle().Subject;
        var opened = await memberQueries.GetAsync(item.Id, token);
        var board = await sharing.Member.GetRequiredService<BoardQueries>().GetAsync(null, token);
        var card = board.Cards.Single(card => card.ProjectId == sharing.SharedId);

        listed.Projects.Select(project => project.Id).Should().Equal(sharing.SharedId);
        listed.Labels.Select(label => label.Id).Should().Equal(open.Id);
        opened!.Projects.Select(project => project.Id).Should().Equal(sharing.SharedId);
        opened.Labels.Select(label => label.Id).Should().Equal(open.Id);

        // The board holds the item once, on the shared card alone, with that project's label and nothing of the private one.
        board.Cards.SelectMany(shown => shown.ItemIds).Should().Equal(item.Id);
        board.ItemsOn(card).Should().ContainSingle().Which.Should().BeEquivalentTo(new BoardItem(item.Id, "Order the paint", "", false, false));
        card.LabelsOf(item.Id).Should().Equal(new ItemLabel(open.Id, open.ProjectId, "open-secret", Colour.Sky));
        board.Cards.SelectMany(shown => shown.Labels.Values).SelectMany(labels => labels).Should().NotContain(label => label.Id == secret.Id);

        (await memberQueries.GetProjectItemsAsync(sharing.PrivateId, token)).Should().BeEmpty();
        (await memberQueries.GetByLabelAsync("secret", token)).Should().BeEmpty();
        (await memberQueries.GetByLabelAsync("open-secret", token)).Should().ContainSingle();
        (await memberQueries.GetMatchingAsync("paint", token)).Should().ContainSingle();
        (await memberQueries.GetMatchingAsync("label:open-secret", token)).Should().ContainSingle();
        (await memberQueries.GetMatchingAsync("label:secret", token)).Should().BeEmpty();
        (await memberQueries.GetMatchingAsync("project:shared", token)).Should().ContainSingle();
        (await memberQueries.GetMatchingAsync("project:private", token)).Should().BeEmpty();
        (await memberQueries.GetAsync(inInbox.Id, token)).Should().BeNull();
        (await memberQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await memberQueries.GetOpenCountsAsync(token)).ByProject.Should().Contain(sharing.SharedId, 1).And.NotContainKey(sharing.PrivateId);
        (await sharing.Member.GetRequiredService<LabelService>().GetLabelsAsync(token)).Should().Contain(label => label.Id == open.Id).And.NotContain(label => label.Id == secret.Id);
        (await ownerQueries.GetAsync(item.Id, token))!.Projects.Should().HaveCount(2);
    }

    [Fact]
    public async Task AMemberOfOneOfAnItemsProjects_SeesItsTick_AndLearnsNothingOfTheOther()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerPlacements = sharing.Owner.GetRequiredService<ItemPlacementService>();
        var memberBoard = sharing.Member.GetRequiredService<BoardQueries>();
        var paint = await ownerItems.CaptureAsync("Buy white paint", sharing.SharedId, token);
        await ownerPlacements.SetInProjectAsync(paint.Id, sharing.PrivateId, true, token);

        var refused = await sharing.Member.GetRequiredService<ItemService>().SetDoneAsync(paint.Id, true, token);
        var before = await memberBoard.GetAsync(null, token);
        var ticked = await ownerItems.SetDoneAsync(paint.Id, true, token);
        var after = await memberBoard.GetAsync(null, token);

        // A viewer's tick stores nothing and says nothing of what is stored; the owner's shows on the member's next load.
        refused.Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, paint.Id));
        ticked.Should().Be(new ItemDoneResult(ChangeOutcome.Saved, paint.Id, true));
        before.Find(paint.Id).Should().BeEquivalentTo(new BoardItem(paint.Id, "Buy white paint", "", false, false));
        after.Find(paint.Id).Should().BeEquivalentTo(new BoardItem(paint.Id, "Buy white paint", "", true, false));

        // The owner has the item on two cards; the member on the shared one alone, and no card of the other project.
        (await sharing.Owner.GetRequiredService<BoardQueries>().GetAsync(null, token)).Cards.Where(card => card.ItemIds.Contains(paint.Id)).Select(card => card.ProjectId).Should().Equal(sharing.SharedId, sharing.PrivateId);
        after.Cards.Where(card => card.ItemIds.Contains(paint.Id)).Select(card => card.ProjectId).Should().Equal(sharing.SharedId);
        after.Cards.Select(card => card.ProjectId).Should().NotContain(sharing.PrivateId);
    }

    [Fact]
    public async Task AMemberOfBothOfAnItemsProjects_SeesEachCardsOwnLabel_AndTakenOutOfOne_KeepsTheItemWithTheOthersLabelAlone()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        await database.AddMemberAsync(sharing.PrivateId, sharing.MemberUser.Id, ProjectRole.Viewer, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerPlacements = sharing.Owner.GetRequiredService<ItemPlacementService>();
        var ownerLabels = sharing.Owner.GetRequiredService<LabelService>();
        var memberBoard = sharing.Member.GetRequiredService<BoardQueries>();
        var labels = await ownerLabels.GetLabelsAsync(token);
        var blue = labels.Single(label => label.ProjectId == sharing.SharedId && label.Name == "urgent");
        var red = labels.Single(label => label.ProjectId == sharing.PrivateId && label.Name == "urgent");
        await ownerLabels.SetColourAsync(blue.Id, Colour.River, token);
        var paint = await ownerItems.CaptureAsync("Buy white paint", sharing.SharedId, token);
        var gutter = await ownerItems.CaptureAsync("Fix the gutter", sharing.PrivateId, token);
        await ownerPlacements.SetInProjectAsync(paint.Id, sharing.PrivateId, true, token);
        await ownerPlacements.SetLabelAsync(paint.Id, blue.Id, true, token);
        await ownerPlacements.SetLabelAsync(paint.Id, red.Id, true, token);

        var both = await memberBoard.GetAsync(null, token);
        var shared = both.Cards.Single(card => card.ProjectId == sharing.SharedId);
        var looked = both.Cards.Single(card => card.ProjectId == sharing.PrivateId);

        // What the member may do in a project is the card's to say, and what to the item itself the item's: the
        // paint can be ticked from the card that is only looked at, since an edited project holds it too.
        (shared.CanEdit, looked.CanEdit).Should().Be((true, false));
        both.ItemsOn(looked).Select(item => (item.Id, item.CanChange)).Should().Equal((gutter.Id, false), (paint.Id, true));
        shared.LabelsOf(paint.Id).Should().Equal(new ItemLabel(blue.Id, blue.ProjectId, "urgent", Colour.River));
        looked.LabelsOf(paint.Id).Should().Equal(new ItemLabel(red.Id, red.ProjectId, "urgent", Colour.Ivy));
        (await sharing.Member.GetRequiredService<ItemQueries>().GetOpenCountsAsync(token)).OfLabel("urgent").Should().Be(1);

        await sharing.Owner.GetRequiredService<SharingService>().RemoveAsync(sharing.PrivateId, sharing.MemberUser.Id, token);

        var one = await memberBoard.GetAsync(null, token);

        one.Cards.Select(card => card.ProjectId).Should().Contain(sharing.SharedId).And.NotContain(sharing.PrivateId);
        one.Cards.SelectMany(card => card.ItemIds).Should().Equal(paint.Id);
        one.Cards.SelectMany(card => card.Labels.Values).SelectMany(shown => shown).Should().Equal(new ItemLabel(blue.Id, blue.ProjectId, "urgent", Colour.River));
    }

    [Fact]
    public async Task SomebodyWhoIsNoMember_SeesNothing_AndChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        await using var stranger = await database.SignInNewUserAsync(token);
        var item = await sharing.Owner.GetRequiredService<ItemService>().CaptureAsync("Order the paint", sharing.SharedId, token);
        var itemService = stranger.GetRequiredService<ItemService>();
        var itemQueries = stranger.GetRequiredService<ItemQueries>();

        await itemService.SetDoneAsync(item.Id, true, token);
        var deleted = await itemService.DeleteAsync(item.Id, token);
        var capture = () => itemService.CaptureAsync("Not mine to add", sharing.SharedId, token);

        deleted.Should().Be(ChangeOutcome.Unavailable);
        await capture.Should().ThrowAsync<InvalidOperationException>();
        (await itemQueries.GetAsync(item.Id, token)).Should().BeNull();
        (await itemQueries.GetProjectItemsAsync(sharing.SharedId, token)).Should().BeEmpty();
        (await stranger.GetRequiredService<ProjectService>().GetAsync(sharing.SharedId, token)).Should().BeNull();
        (await sharing.Owner.GetRequiredService<ItemQueries>().GetAsync(item.Id, token))!.IsDone.Should().BeFalse();
    }

    [Fact]
    public async Task AnEditor_AddsAndChangesItems_WhichAreTheOwners()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();

        var added = await memberItems.CaptureAsync("Bring the ladder", sharing.SharedId, token);
        var existing = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await memberItems.RewriteAsync(existing, "Order the white paint", "Two tins.", token);
        await memberItems.SetDoneAsync(existing.Id, true, token);

        await using var context = database.CreateContext();
        var stored = await context.Items.SingleAsync(item => item.Id == added.Id, token);

        stored.OwnerId.Should().Be(sharing.OwnerUser.Id);
        stored.CreatedById.Should().Be(sharing.MemberUser.Id);
        (await ownerQueries.GetProjectItemsAsync(sharing.SharedId, token)).Select(item => item.Id).Should().BeEquivalentTo([added.Id, existing.Id]);
        (await ownerQueries.GetAsync(existing.Id, token)).Should().Match<ItemDetails>(item => item.Title == "Order the white paint" && item.Body == "Two tins." && item.IsDone);
    }

    [Fact]
    public async Task OnlyAnItemsOwner_DeletesIt_AndAnEditorArchivesInstead()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();
        var ofOwner = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var addedByMember = await memberItems.CaptureAsync("Buy brushes", sharing.SharedId, token);
        var ofMember = await memberItems.CaptureAsync("My own", token);

        // What a page is told: the member changes the shared items and deletes none of them, the one the member
        // added included, which is the owner's.
        (await memberQueries.GetProjectItemsAsync(sharing.SharedId, token)).Should().HaveCount(2).And.OnlyContain(item => item.CanChange && !item.CanDelete);
        (await memberQueries.GetInboxAsync(token)).Should().ContainSingle().Which.CanDelete.Should().BeTrue();
        (await ownerQueries.GetProjectItemsAsync(sharing.SharedId, token)).Should().HaveCount(2).And.OnlyContain(item => item.CanDelete);
        (await memberQueries.GetAsync(addedByMember.Id, token))!.CanDelete.Should().BeFalse();

        // Rows of several owners selected: the member's own goes, the owner's two are passed over.
        (await memberItems.DeleteAsync(ofOwner.Id, token)).Should().Be(ChangeOutcome.Unavailable);
        (await memberItems.DeleteAsync([ofOwner.Id, addedByMember.Id, ofMember.Id], token)).Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 1, PassedOver: 2));
        (await memberQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await ownerQueries.GetProjectItemsAsync(sharing.SharedId, token)).Select(item => item.Id).Should().BeEquivalentTo([ofOwner.Id, addedByMember.Id]);

        // An editor archives, which the owner undoes, and the owner deletes what the member added.
        (await memberItems.SetArchivedAsync(ofOwner.Id, true, token)).Should().Be(ChangeOutcome.Saved);
        (await ownerItems.SetArchivedAsync(ofOwner.Id, false, token)).Should().Be(ChangeOutcome.Saved);
        (await ownerItems.DeleteAsync(addedByMember.Id, token)).Should().Be(ChangeOutcome.Saved);
        (await memberQueries.GetProjectItemsAsync(sharing.SharedId, token)).Select(item => item.Id).Should().Equal(ofOwner.Id);
    }

    [Fact]
    public async Task AViewer_ChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberPlacements = sharing.Member.GetRequiredService<ItemPlacementService>();
        var memberLabels = sharing.Member.GetRequiredService<LabelService>();
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var label = await sharing.Owner.GetRequiredService<LabelService>().CreateAsync(sharing.SharedId, "soon", Colour.Sky, token);

        var saved = await memberItems.RewriteAsync(item, "Changed", "Changed", token);
        var done = await memberItems.SetDoneAsync(item.Id, true, token);
        var several = await memberItems.SetDoneAsync([item.Id], true, token);
        await memberItems.SetStarredAsync(item.Id, true, token);

        ChangeOutcome[] refused =
        [
            await memberItems.DeleteAsync(item.Id, token),
            await memberItems.SetArchivedAsync(item.Id, true, token),
            await memberPlacements.SetLabelAsync(item.Id, label.Id, true, token),
            await memberPlacements.AddLabelByNameAsync(item.Id, "new", Colour.Sky, sharing.SharedId, token),
            await memberPlacements.SetInProjectAsync(item.Id, sharing.SharedId, false, token)
        ];

        await memberLabels.RenameAsync(label.Id, "changed", token);
        await memberLabels.SetColourAsync(label.Id, Colour.Ivy, token);
        await memberLabels.DeleteAsync(label.Id, token);
        var capture = () => memberItems.CaptureAsync("Not mine to add", sharing.SharedId, token);
        var createLabel = () => memberLabels.CreateAsync(sharing.SharedId, "new", Colour.Sky, token);

        await capture.Should().ThrowAsync<InvalidOperationException>();
        await createLabel.Should().ThrowAsync<InvalidOperationException>();

        // Every change says that the item is not the viewer's to change, and does not pass for one that worked.
        saved.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));
        done.Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, item.Id));
        several.Should().Be(new ItemsChangeResult(ChangeOutcome.Unavailable, PassedOver: 1));
        refused.Should().OnlyContain(outcome => outcome == ChangeOutcome.Unavailable);

        var stored = await ownerQueries.GetAsync(item.Id, token);

        stored.Should().Match<ItemDetails>(unchanged => unchanged.Title == "Order the paint" && unchanged.Body == "" && !unchanged.IsDone && !unchanged.IsStarred && !unchanged.IsArchived);
        stored!.Labels.Should().BeEmpty();
        stored.Projects.Select(project => project.Id).Should().Equal(sharing.SharedId);
        (await sharing.Owner.GetRequiredService<LabelService>().GetLabelsAsync(token)).Should().Contain(unchanged => unchanged.Id == label.Id && unchanged.Name == "soon" && unchanged.Colour == Colour.Sky);
    }

    [Fact]
    public async Task AnEditor_LabelsWithTheSharedProjectsLabels_AndEditsThem()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerPlacements = sharing.Owner.GetRequiredService<ItemPlacementService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var ownerLabels = sharing.Owner.GetRequiredService<LabelService>();
        var memberLabels = sharing.Member.GetRequiredService<LabelService>();
        var memberPlacements = sharing.Member.GetRequiredService<ItemPlacementService>();
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerPlacements.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);
        var secret = await ownerLabels.CreateAsync(sharing.PrivateId, "secret", Colour.Ivy, token);
        await ownerPlacements.SetLabelAsync(item.Id, secret.Id, true, token);

        var soon = await memberLabels.CreateAsync(sharing.SharedId, "soon", Colour.Sky, token);
        await memberPlacements.SetLabelAsync(item.Id, soon.Id, true, token);
        await memberPlacements.AddLabelByNameAsync(item.Id, "autumn", Colour.Plane, null, token);
        await memberLabels.RenameAsync(soon.Id, "sooner", token);

        // Somebody else's label, which the editor cannot see, stays as it is.
        await memberPlacements.SetLabelAsync(item.Id, secret.Id, false, token);
        await memberLabels.RenameAsync(secret.Id, "found", token);
        await memberLabels.DeleteAsync(secret.Id, token);

        var stored = await ownerQueries.GetAsync(item.Id, token);

        stored!.Labels.Select(label => label.Name).Should().BeEquivalentTo("sooner", "autumn", "secret");
        stored.Labels.Single(label => label.Name == "autumn").ProjectId.Should().Be(sharing.SharedId);
    }

    [Fact]
    public async Task ASharedItem_StaysAmongItsOwnersProjects()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerPlacements = sharing.Owner.GetRequiredService<ItemPlacementService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberPlacements = sharing.Member.GetRequiredService<ItemPlacementService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();
        var ownProject = await sharing.Member.GetRequiredService<ProjectService>().CreateAsync("The member's own", token);
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerPlacements.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);
        var own = await memberItems.CaptureAsync("The member's own item", token);

        ChangeOutcome[] refused =
        [
            await memberPlacements.SetInProjectAsync(item.Id, ownProject.Id, true, token),
            await memberPlacements.MoveToProjectAsync(item.Id, sharing.SharedId, ownProject.Id, token),
            await memberPlacements.SetInProjectAsync(item.Id, sharing.PrivateId, false, token),
            await memberPlacements.SetInProjectAsync(own.Id, sharing.SharedId, true, token)
        ];

        refused.Should().OnlyContain(outcome => outcome == ChangeOutcome.Unavailable);
        (await ownerQueries.GetAsync(item.Id, token))!.Projects.Select(project => project.Id).Should().BeEquivalentTo([sharing.SharedId, sharing.PrivateId]);
        (await memberQueries.GetAsync(own.Id, token))!.Projects.Should().ContainSingle().Which.IsInbox.Should().BeTrue();

        // Of two items added to the member's own project at once, the member's own goes and the shared one is passed over.
        var several = await memberPlacements.AddToProjectAsync([item.Id, own.Id], ownProject.Id, token);

        several.Should().Be(new ItemsChangeResult(ChangeOutcome.Saved, Changed: 1, PassedOver: 1));
        (await ownerQueries.GetAsync(item.Id, token))!.Projects.Select(project => project.Id).Should().BeEquivalentTo([sharing.SharedId, sharing.PrivateId]);
        (await memberQueries.GetAsync(own.Id, token))!.Projects.Should().ContainSingle().Which.Id.Should().Be(ownProject.Id);
    }

    [Fact]
    public async Task AnItemTakenOutOfItsLastProject_GoesToItsOwnersInbox()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberPlacements = sharing.Member.GetRequiredService<ItemPlacementService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();
        var item = await memberItems.CaptureAsync("Bring the ladder", sharing.SharedId, token);

        await memberPlacements.SetInProjectAsync(item.Id, sharing.SharedId, false, token);

        (await ownerQueries.GetInboxAsync(token)).Should().ContainSingle(inInbox => inInbox.Id == item.Id);
        (await memberQueries.GetAsync(item.Id, token)).Should().BeNull();
        (await memberQueries.GetInboxAsync(token)).Should().BeEmpty();
    }

    // The inbox rule counts every project that holds an item, also one the member who makes the change does not see.
    [Fact]
    public async Task AnItemTakenOutOfTheSharedProject_StaysOutOfTheInbox_WhileAProjectTheMemberDoesNotSeeHoldsIt()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerPlacements = sharing.Owner.GetRequiredService<ItemPlacementService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberPlacements = sharing.Member.GetRequiredService<ItemPlacementService>();
        var item = await sharing.Owner.GetRequiredService<ItemService>().CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerPlacements.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);

        var outcome = await memberPlacements.SetInProjectAsync(item.Id, sharing.SharedId, false, token);

        outcome.Should().Be(ChangeOutcome.Saved);
        (await ownerQueries.GetInboxAsync(token)).Should().BeEmpty();
        (await ownerQueries.GetAsync(item.Id, token))!.Projects.Select(project => project.Id).Should().Equal(sharing.PrivateId);
        (await sharing.Member.GetRequiredService<ItemQueries>().GetAsync(item.Id, token)).Should().BeNull();

        // Put back by the owner and taken out of the private project: the member's change now leaves it in no
        // project, and it goes to the owner's inbox.
        await ownerPlacements.MoveToProjectAsync(item.Id, sharing.PrivateId, sharing.SharedId, token);
        await memberPlacements.SetInProjectAsync(item.Id, sharing.SharedId, false, token);

        (await ownerQueries.GetInboxAsync(token)).Should().ContainSingle(inInbox => inInbox.Id == item.Id);
    }

    [Theory]
    [InlineData(ProjectRole.Editor)]
    [InlineData(ProjectRole.Viewer)]
    public async Task OnlyTheOwner_RenamesColoursAndDeletesTheProject(ProjectRole role)
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(role, token);
        var memberProjects = sharing.Member.GetRequiredService<ProjectService>();

        await memberProjects.RenameAsync(sharing.SharedId, "Taken over", token);
        await memberProjects.SetColourAsync(sharing.SharedId, Colour.Ivy, token);
        await memberProjects.DeleteAsync(sharing.SharedId, token);

        (await sharing.Owner.GetRequiredService<ProjectService>().GetAsync(sharing.SharedId, token)).Should().Match<ProjectSummary>(project => project.Name == "Shared" && project.Colour == null);
    }

    [Fact]
    public async Task AMembersArrangementOfTheCards_IsTheMembersOwn_AViewersToo()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var memberProjects = sharing.Member.GetRequiredService<ProjectService>();
        var first = await memberProjects.CreateAsync("First", token);
        var second = await memberProjects.CreateAsync("Second", token);
        var memberBoard = sharing.Member.GetRequiredService<BoardQueries>();
        var ownerBoard = sharing.Owner.GetRequiredService<BoardQueries>();
        var oneColumn = new ArrangementKey(null, 1);
        var ownerBefore = (await ownerBoard.GetAsync(null, token)).Cards.Select(card => card.ProjectId).ToList();

        // The shared project came to the member before the two the member made, so its card stands before theirs.
        (await memberBoard.GetAsync(null, token)).Cards.Where(card => !card.IsInbox).Select(card => card.ProjectId).Should().Equal(sharing.SharedId, first.Id, second.Id);

        await sharing.Member.GetRequiredService<CardArrangementService>().MoveOntoAsync(oneColumn, sharing.SharedId, second.Id, token);

        (await memberBoard.GetAsync(null, token)).ColumnsFor(1)[0].Where(card => !card.IsInbox).Select(card => card.ProjectId).Should().Equal(first.Id, second.Id, sharing.SharedId);
        (await ownerBoard.GetAsync(null, token)).Should().Match<Board>(board => !board.HasArrangements && board.Cards.Select(card => card.ProjectId).SequenceEqual(ownerBefore));

        var third = await memberProjects.CreateAsync("Third", token);

        (await memberBoard.GetAsync(null, token)).ColumnsFor(1)[0][^1].ProjectId.Should().Be(third.Id);
    }

    [Fact]
    public async Task AMember_PutsTheSharedProjectInAViewOfTheirOwn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var viewService = sharing.Member.GetRequiredService<ViewService>();
        var view = await viewService.CreateAsync("Together", token);

        await viewService.SetProjectAsync(view.Id, sharing.SharedId, true, token);
        await viewService.SetProjectAsync(view.Id, sharing.PrivateId, true, token);

        (await viewService.GetViewsAsync(token)).Should().ContainSingle().Which.Projects.Select(project => project.Id).Should().Equal(sharing.SharedId);
        (await sharing.Member.GetRequiredService<BoardQueries>().GetAsync(view.Id, token)).Cards.Should().Contain(card => card.ProjectId == sharing.SharedId);
    }

    [Fact]
    public async Task AStar_IsThePersonsOwn_AndAViewerStarsToo()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var hidden = await ownerItems.CaptureAsync("Not shared", sharing.PrivateId, token);

        await memberItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(hidden.Id, true, token);

        (await memberQueries.GetStarredAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
        (await memberQueries.GetAsync(item.Id, token))!.IsStarred.Should().BeTrue();
        (await memberQueries.GetProjectItemsAsync(sharing.SharedId, token)).Should().ContainSingle().Which.IsStarred.Should().BeTrue();
        (await memberQueries.GetOpenCountsAsync(token)).Starred.Should().Be(1);
        (await ownerQueries.GetStarredAsync(token)).Should().BeEmpty();
        (await ownerQueries.GetOpenCountsAsync(token)).Starred.Should().Be(0);

        // A star is no change to the item.
        var forOwner = await ownerQueries.GetAsync(item.Id, token);
        forOwner!.IsStarred.Should().BeFalse();
        forOwner.UpdatedAt.Should().Be(forOwner.CreatedAt);

        await ownerItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(item.Id, false, token);

        (await memberQueries.GetStarredAsync(token)).Should().BeEmpty();
        (await ownerQueries.GetStarredAsync(token)).Should().ContainSingle().Which.IsStarred.Should().BeTrue();

        await using var context = database.CreateContext();

        (await context.ItemStars.Where(star => star.ItemId == item.Id || star.ItemId == hidden.Id).Select(star => star.UserId).ToListAsync(token)).Should().Equal(sharing.OwnerUser.Id);
    }

    [Fact]
    public async Task AMemberWhoLeaves_TakesTheirStarsOnWhatTheyDoNotSeeAnyMore()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();
        var shared = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var own = await memberItems.CaptureAsync("The member's own", token);
        await ownerItems.SetStarredAsync(shared.Id, true, token);
        await memberItems.SetStarredAsync(shared.Id, true, token);
        await memberItems.SetStarredAsync(own.Id, true, token);

        await sharing.Member.GetRequiredService<SharingService>().LeaveAsync(sharing.SharedId, token);

        await using var context = database.CreateContext();
        var stars = await context.ItemStars.Where(star => star.ItemId == shared.Id || star.ItemId == own.Id).OrderBy(star => star.ItemId).Select(star => new { star.ItemId, star.UserId }).ToListAsync(token);

        stars.Should().Equal(new { ItemId = shared.Id, UserId = sharing.OwnerUser.Id }, new { ItemId = own.Id, UserId = sharing.MemberUser.Id });
        (await memberQueries.GetStarredAsync(token)).Should().ContainSingle().Which.Id.Should().Be(own.Id);
    }

    [Fact]
    public async Task AnItem_SaysWhoAddedIt()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();
        var byMember = await memberItems.CaptureAsync("Bring the ladder", sharing.SharedId, token);
        var byOwner = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);

        (await ownerQueries.GetAsync(byMember.Id, token))!.AddedBy.Should().Be(sharing.MemberUser.DisplayName);
        (await memberQueries.GetAsync(byMember.Id, token))!.AddedBy.Should().Be(sharing.MemberUser.DisplayName);
        (await memberQueries.GetAsync(byOwner.Id, token))!.AddedBy.Should().Be(sharing.OwnerUser.DisplayName);

        // Her own item, which she added herself, says only when.
        (await ownerQueries.GetAsync(byOwner.Id, token))!.AddedBy.Should().BeNull();
    }

    // An owner with a project that is shared with a second user in the given role, and one that is not.
    [Theory]
    [InlineData(ProjectRole.Viewer)]
    [InlineData(ProjectRole.Editor)]
    public async Task AMember_IsOfferedAsParents_TheOpenItemsOfTheSameProject_AndOfASharedOneOnlyAsAnEditor(ProjectRole role)
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(role, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var paint = await ownerItems.CaptureAsync("Paint the shed", sharing.SharedId, token);
        var roof = await ownerItems.CaptureAsync("Mend the roof", sharing.SharedId, token);
        var finished = await ownerItems.CaptureAsync("Buy the paint", sharing.SharedId, token);
        var secret = await ownerItems.CaptureAsync("The owner's own", sharing.PrivateId, token);
        var felt = (await sharing.Owner.GetRequiredService<SubtaskService>().AddAsync(roof.Id, "Order the felt", token))!;
        await ownerItems.SetDoneAsync(finished.Id, true, token);
        var mine = await memberItems.CaptureAsync("The member's own", token);
        var mineToo = await memberItems.CaptureAsync("Another of the member's", token);
        var ownerQueries = sharing.Owner.GetRequiredService<ItemQueries>();
        var memberQueries = sharing.Member.GetRequiredService<ItemQueries>();

        // The owner is offered the open items of the same project: not a done one, a subtask or one of another project.
        (await ownerQueries.GetPossibleParentsAsync(paint.Id, token)).Should().Equal(new ItemTitle(roof.Id, "Mend the roof"));
        (await ownerQueries.GetPossibleParentsAsync(secret.Id, token)).Should().BeEmpty();
        (await ownerQueries.GetPossibleParentsAsync(felt.Id, token)).Should().BeEmpty();

        // A member is offered them as an editor alone, and never across owners.
        (await memberQueries.GetPossibleParentsAsync(paint.Id, token)).Select(parent => parent.Id).Should().Equal(role == ProjectRole.Editor ? [roof.Id] : []);
        (await memberQueries.GetPossibleParentsAsync(secret.Id, token)).Should().BeEmpty();
        (await memberQueries.GetPossibleParentsAsync(mine.Id, token)).Should().Equal(new ItemTitle(mineToo.Id, "Another of the member's"));
    }

    private async Task<Sharing> ShareAsync(ProjectRole role, CancellationToken token)
    {
        var (owner, ownerUser) = await database.CreateServicesForNewUserAsync(token);
        var (member, memberUser) = await database.CreateServicesForNewUserAsync(token);
        var projectService = owner.GetRequiredService<ProjectService>();
        var shared = await projectService.CreateAsync("Shared", token);
        var notShared = await projectService.CreateAsync("Private", token);
        await database.AddMemberAsync(shared.Id, memberUser.Id, role, token);

        return new Sharing(owner, member, ownerUser, memberUser, shared.Id, notShared.Id);
    }

    private sealed record Sharing(ServiceProvider Owner, ServiceProvider Member, User OwnerUser, User MemberUser, int SharedId, int PrivateId) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Owner.DisposeAsync();
            await Member.DisposeAsync();
        }
    }
}