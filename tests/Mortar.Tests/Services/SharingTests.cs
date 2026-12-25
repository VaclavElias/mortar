namespace Mortar.Tests.Services;

/// <summary>
/// A project shared with a second user: what a member sees, what an editor may change and a viewer may not,
/// and what stays the owner's. The member is added in the database, as nothing invites one yet.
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

        projects.Should().ContainSingle().Which.Should().Match<Project>(project => project.Id == sharing.SharedId && project.Role == ProjectRole.Viewer && !project.CanEdit);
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
        var ownerLabels = sharing.Owner.GetRequiredService<LabelService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();

        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerItems.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);
        var open = await ownerLabels.CreateAsync(sharing.SharedId, "open-secret", Colour.Sky, token);
        var secret = await ownerLabels.CreateAsync(sharing.PrivateId, "secret", Colour.Ivy, token);
        await ownerItems.SetLabelAsync(item.Id, open.Id, true, token);
        await ownerItems.SetLabelAsync(item.Id, secret.Id, true, token);
        var inInbox = await ownerItems.CaptureAsync("The owner's own", token);

        var listed = (await memberItems.GetProjectItemsAsync(sharing.SharedId, token)).Should().ContainSingle().Subject;
        var opened = await memberItems.GetAsync(item.Id, token);
        var board = await sharing.Member.GetRequiredService<BoardQueries>().GetAsync(null, token);
        var card = board.Cards.Single(card => card.ProjectId == sharing.SharedId);

        listed.Projects.Select(project => project.Id).Should().Equal(sharing.SharedId);
        listed.Labels.Select(label => label.Id).Should().Equal(open.Id);
        opened!.Projects.Select(project => project.Id).Should().Equal(sharing.SharedId);
        opened.Labels.Select(label => label.Id).Should().Equal(open.Id);

        // The board holds the item once, on the shared card alone, with that project's label and nothing of the private one.
        board.Cards.SelectMany(shown => shown.ItemIds).Should().Equal(item.Id);
        board.ItemsOn(card).Should().ContainSingle().Which.Should().Be(new BoardItem(item.Id, "Order the paint", "", false, false));
        card.LabelsOf(item.Id).Should().Equal(new BoardLabel(open.Id, "open-secret", Colour.Sky));
        board.Cards.SelectMany(shown => shown.Labels.Values).SelectMany(labels => labels).Should().NotContain(label => label.Id == secret.Id);

        (await memberItems.GetProjectItemsAsync(sharing.PrivateId, token)).Should().BeEmpty();
        (await memberItems.GetByLabelAsync("secret", token)).Should().BeEmpty();
        (await memberItems.GetByLabelAsync("open-secret", token)).Should().ContainSingle();
        (await memberItems.GetMatchingAsync("paint", token)).Should().ContainSingle();
        (await memberItems.GetMatchingAsync("label:open-secret", token)).Should().ContainSingle();
        (await memberItems.GetMatchingAsync("label:secret", token)).Should().BeEmpty();
        (await memberItems.GetMatchingAsync("project:shared", token)).Should().ContainSingle();
        (await memberItems.GetMatchingAsync("project:private", token)).Should().BeEmpty();
        (await memberItems.GetAsync(inInbox.Id, token)).Should().BeNull();
        (await memberItems.GetInboxAsync(token)).Should().BeEmpty();
        (await memberItems.GetOpenCountsAsync(token)).ByProject.Should().Contain(sharing.SharedId, 1).And.NotContainKey(sharing.PrivateId);
        (await sharing.Member.GetRequiredService<LabelService>().GetLabelsAsync(token)).Should().Contain(label => label.Id == open.Id).And.NotContain(label => label.Id == secret.Id);
        (await ownerItems.GetAsync(item.Id, token))!.Projects.Should().HaveCount(2);
    }

    [Fact]
    public async Task AMemberOfOneOfAnItemsProjects_SeesItsTick_AndLearnsNothingOfTheOther()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var memberBoard = sharing.Member.GetRequiredService<BoardQueries>();
        var paint = await ownerItems.CaptureAsync("Buy white paint", sharing.SharedId, token);
        await ownerItems.SetInProjectAsync(paint.Id, sharing.PrivateId, true, token);

        var refused = await sharing.Member.GetRequiredService<ItemService>().SetDoneAsync(paint.Id, true, token);
        var before = await memberBoard.GetAsync(null, token);
        var ticked = await ownerItems.SetDoneAsync(paint.Id, true, token);
        var after = await memberBoard.GetAsync(null, token);

        // A viewer's tick stores nothing and says nothing of what is stored; the owner's shows on the member's next load.
        refused.Should().Be(new ItemDoneResult(ChangeOutcome.Unavailable, paint.Id));
        ticked.Should().Be(new ItemDoneResult(ChangeOutcome.Saved, paint.Id, true));
        before.Find(paint.Id).Should().Be(new BoardItem(paint.Id, "Buy white paint", "", false, false));
        after.Find(paint.Id).Should().Be(new BoardItem(paint.Id, "Buy white paint", "", true, false));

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
        var ownerLabels = sharing.Owner.GetRequiredService<LabelService>();
        var memberBoard = sharing.Member.GetRequiredService<BoardQueries>();
        var labels = await ownerLabels.GetLabelsAsync(token);
        var blue = labels.Single(label => label.ProjectId == sharing.SharedId && label.Name == "urgent");
        var red = labels.Single(label => label.ProjectId == sharing.PrivateId && label.Name == "urgent");
        await ownerLabels.SetColourAsync(blue.Id, Colour.River, token);
        var paint = await ownerItems.CaptureAsync("Buy white paint", sharing.SharedId, token);
        var gutter = await ownerItems.CaptureAsync("Fix the gutter", sharing.PrivateId, token);
        await ownerItems.SetInProjectAsync(paint.Id, sharing.PrivateId, true, token);
        await ownerItems.SetLabelAsync(paint.Id, blue.Id, true, token);
        await ownerItems.SetLabelAsync(paint.Id, red.Id, true, token);

        var both = await memberBoard.GetAsync(null, token);
        var shared = both.Cards.Single(card => card.ProjectId == sharing.SharedId);
        var looked = both.Cards.Single(card => card.ProjectId == sharing.PrivateId);

        // What the member may do in a project is the card's to say, and what to the item itself the item's: the
        // paint can be ticked from the card that is only looked at, since an edited project holds it too.
        (shared.CanEdit, looked.CanEdit).Should().Be((true, false));
        both.ItemsOn(looked).Select(item => (item.Id, item.CanChange)).Should().Equal((gutter.Id, false), (paint.Id, true));
        shared.LabelsOf(paint.Id).Should().Equal(new BoardLabel(blue.Id, "urgent", Colour.River));
        looked.LabelsOf(paint.Id).Should().Equal(new BoardLabel(red.Id, "urgent", Colour.Ivy));
        (await sharing.Member.GetRequiredService<ItemService>().GetOpenCountsAsync(token)).OfLabel("urgent").Should().Be(1);

        await sharing.Owner.GetRequiredService<SharingService>().RemoveAsync(sharing.PrivateId, sharing.MemberUser.Id, token);

        var one = await memberBoard.GetAsync(null, token);

        one.Cards.Select(card => card.ProjectId).Should().Contain(sharing.SharedId).And.NotContain(sharing.PrivateId);
        one.Cards.SelectMany(card => card.ItemIds).Should().Equal(paint.Id);
        one.Cards.SelectMany(card => card.Labels.Values).SelectMany(shown => shown).Should().Equal(new BoardLabel(blue.Id, "urgent", Colour.River));
    }

    [Fact]
    public async Task SomebodyWhoIsNoMember_SeesNothing_AndChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        await using var stranger = await database.SignInNewUserAsync(token);
        var item = await sharing.Owner.GetRequiredService<ItemService>().CaptureAsync("Order the paint", sharing.SharedId, token);
        var itemService = stranger.GetRequiredService<ItemService>();

        await itemService.SetDoneAsync(item.Id, true, token);
        var capture = () => itemService.CaptureAsync("Not mine to add", sharing.SharedId, token);

        await capture.Should().ThrowAsync<InvalidOperationException>();
        (await itemService.GetAsync(item.Id, token)).Should().BeNull();
        (await itemService.GetProjectItemsAsync(sharing.SharedId, token)).Should().BeEmpty();
        (await stranger.GetRequiredService<ProjectService>().GetAsync(sharing.SharedId, token)).Should().BeNull();
        (await sharing.Owner.GetRequiredService<ItemService>().GetAsync(item.Id, token))!.IsDone.Should().BeFalse();
    }

    [Fact]
    public async Task AnEditor_AddsAndChangesItems_WhichAreTheOwners()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();

        var added = await memberItems.CaptureAsync("Bring the ladder", sharing.SharedId, token);
        var existing = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await memberItems.RewriteAsync(existing, "Order the white paint", "Two tins.", token);
        await memberItems.SetDoneAsync(existing.Id, true, token);

        await using var context = database.CreateContext();
        var stored = await context.Items.SingleAsync(item => item.Id == added.Id, token);

        stored.OwnerId.Should().Be(sharing.OwnerUser.Id);
        stored.CreatedById.Should().Be(sharing.MemberUser.Id);
        (await ownerItems.GetProjectItemsAsync(sharing.SharedId, token)).Select(item => item.Id).Should().BeEquivalentTo([added.Id, existing.Id]);
        (await ownerItems.GetAsync(existing.Id, token)).Should().Match<Item>(item => item.Title == "Order the white paint" && item.Body == "Two tins." && item.IsDone);
    }

    [Fact]
    public async Task AViewer_ChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Viewer, token);
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberLabels = sharing.Member.GetRequiredService<LabelService>();
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var label = await sharing.Owner.GetRequiredService<LabelService>().CreateAsync(sharing.SharedId, "soon", Colour.Sky, token);

        var saved = await memberItems.RewriteAsync(item, "Changed", "Changed", token);
        await memberItems.SetDoneAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetArchivedAsync(item.Id, true, token);
        await memberItems.SetLabelAsync(item.Id, label.Id, true, token);
        await memberItems.AddLabelByNameAsync(item.Id, "new", Colour.Sky, sharing.SharedId, token);
        await memberItems.SetInProjectAsync(item.Id, sharing.SharedId, false, token);
        await memberLabels.RenameAsync(label.Id, "changed", token);
        await memberLabels.SetColourAsync(label.Id, Colour.Ivy, token);
        await memberLabels.DeleteAsync(label.Id, token);
        var capture = () => memberItems.CaptureAsync("Not mine to add", sharing.SharedId, token);
        var createLabel = () => memberLabels.CreateAsync(sharing.SharedId, "new", Colour.Sky, token);

        await capture.Should().ThrowAsync<InvalidOperationException>();
        await createLabel.Should().ThrowAsync<InvalidOperationException>();
        saved.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));

        var stored = await ownerItems.GetAsync(item.Id, token);

        stored.Should().Match<Item>(unchanged => unchanged.Title == "Order the paint" && unchanged.Body == "" && !unchanged.IsDone && !unchanged.IsStarred && !unchanged.IsArchived);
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
        var ownerLabels = sharing.Owner.GetRequiredService<LabelService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var memberLabels = sharing.Member.GetRequiredService<LabelService>();
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerItems.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);
        var secret = await ownerLabels.CreateAsync(sharing.PrivateId, "secret", Colour.Ivy, token);
        await ownerItems.SetLabelAsync(item.Id, secret.Id, true, token);

        var soon = await memberLabels.CreateAsync(sharing.SharedId, "soon", Colour.Sky, token);
        await memberItems.SetLabelAsync(item.Id, soon.Id, true, token);
        await memberItems.AddLabelByNameAsync(item.Id, "autumn", Colour.Plane, null, token);
        await memberLabels.RenameAsync(soon.Id, "sooner", token);

        // Somebody else's label, which the editor cannot see, stays as it is.
        await memberItems.SetLabelAsync(item.Id, secret.Id, false, token);
        await memberLabels.RenameAsync(secret.Id, "found", token);
        await memberLabels.DeleteAsync(secret.Id, token);

        var stored = await ownerItems.GetAsync(item.Id, token);

        stored!.Labels.Select(label => label.Name).Should().BeEquivalentTo("sooner", "autumn", "secret");
        stored.Labels.Single(label => label.Name == "autumn").ProjectId.Should().Be(sharing.SharedId);
    }

    [Fact]
    public async Task ASharedItem_StaysAmongItsOwnersProjects()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var ownProject = await sharing.Member.GetRequiredService<ProjectService>().CreateAsync("The member's own", token);
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        await ownerItems.SetInProjectAsync(item.Id, sharing.PrivateId, true, token);
        var own = await memberItems.CaptureAsync("The member's own item", token);

        await memberItems.SetInProjectAsync(item.Id, ownProject.Id, true, token);
        await memberItems.MoveToProjectAsync(item.Id, sharing.SharedId, ownProject.Id, token);
        await memberItems.SetInProjectAsync(item.Id, sharing.PrivateId, false, token);
        await memberItems.SetInProjectAsync(own.Id, sharing.SharedId, true, token);

        (await ownerItems.GetAsync(item.Id, token))!.Projects.Select(project => project.Id).Should().BeEquivalentTo([sharing.SharedId, sharing.PrivateId]);
        (await memberItems.GetAsync(own.Id, token))!.Projects.Should().ContainSingle().Which.IsInbox.Should().BeTrue();
    }

    [Fact]
    public async Task AnItemTakenOutOfItsLastProject_GoesToItsOwnersInbox()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var item = await memberItems.CaptureAsync("Bring the ladder", sharing.SharedId, token);

        await memberItems.SetInProjectAsync(item.Id, sharing.SharedId, false, token);

        (await ownerItems.GetInboxAsync(token)).Should().ContainSingle(inInbox => inInbox.Id == item.Id);
        (await memberItems.GetAsync(item.Id, token)).Should().BeNull();
        (await memberItems.GetInboxAsync(token)).Should().BeEmpty();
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

        (await sharing.Owner.GetRequiredService<ProjectService>().GetAsync(sharing.SharedId, token)).Should().Match<Project>(project => project.Name == "Shared" && project.Colour == null);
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
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var item = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var hidden = await ownerItems.CaptureAsync("Not shared", sharing.PrivateId, token);

        await memberItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(hidden.Id, true, token);

        (await memberItems.GetStarredAsync(token)).Should().ContainSingle().Which.Id.Should().Be(item.Id);
        (await memberItems.GetAsync(item.Id, token))!.IsStarred.Should().BeTrue();
        (await memberItems.GetProjectItemsAsync(sharing.SharedId, token)).Should().ContainSingle().Which.IsStarred.Should().BeTrue();
        (await memberItems.GetOpenCountsAsync(token)).Starred.Should().Be(1);
        (await ownerItems.GetStarredAsync(token)).Should().BeEmpty();
        (await ownerItems.GetOpenCountsAsync(token)).Starred.Should().Be(0);

        // A star is no change to the item.
        var forOwner = await ownerItems.GetAsync(item.Id, token);
        forOwner!.IsStarred.Should().BeFalse();
        forOwner.UpdatedAt.Should().Be(forOwner.CreatedAt);

        await ownerItems.SetStarredAsync(item.Id, true, token);
        await memberItems.SetStarredAsync(item.Id, false, token);

        (await memberItems.GetStarredAsync(token)).Should().BeEmpty();
        (await ownerItems.GetStarredAsync(token)).Should().ContainSingle().Which.IsStarred.Should().BeTrue();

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
        var shared = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);
        var own = await memberItems.CaptureAsync("The member's own", token);
        await ownerItems.SetStarredAsync(shared.Id, true, token);
        await memberItems.SetStarredAsync(shared.Id, true, token);
        await memberItems.SetStarredAsync(own.Id, true, token);

        await sharing.Member.GetRequiredService<SharingService>().LeaveAsync(sharing.SharedId, token);

        await using var context = database.CreateContext();
        var stars = await context.ItemStars.Where(star => star.ItemId == shared.Id || star.ItemId == own.Id).OrderBy(star => star.ItemId).Select(star => new { star.ItemId, star.UserId }).ToListAsync(token);

        stars.Should().Equal(new { ItemId = shared.Id, UserId = sharing.OwnerUser.Id }, new { ItemId = own.Id, UserId = sharing.MemberUser.Id });
        (await memberItems.GetStarredAsync(token)).Should().ContainSingle().Which.Id.Should().Be(own.Id);
    }

    [Fact]
    public async Task AnItem_SaysWhoAddedIt()
    {
        var token = TestContext.Current.CancellationToken;
        await using var sharing = await ShareAsync(ProjectRole.Editor, token);
        var ownerItems = sharing.Owner.GetRequiredService<ItemService>();
        var memberItems = sharing.Member.GetRequiredService<ItemService>();
        var byMember = await memberItems.CaptureAsync("Bring the ladder", sharing.SharedId, token);
        var byOwner = await ownerItems.CaptureAsync("Order the paint", sharing.SharedId, token);

        (await ownerItems.GetAsync(byMember.Id, token))!.CreatedBy!.DisplayName.Should().Be(sharing.MemberUser.DisplayName);
        (await memberItems.GetAsync(byMember.Id, token))!.CreatedBy!.Id.Should().Be(sharing.MemberUser.Id);
        (await memberItems.GetAsync(byOwner.Id, token))!.CreatedBy!.DisplayName.Should().Be(sharing.OwnerUser.DisplayName);
    }

    // An owner with a project that is shared with a second user in the given role, and one that is not.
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