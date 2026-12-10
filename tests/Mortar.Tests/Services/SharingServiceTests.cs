namespace Mortar.Tests.Services;

/// <summary>
/// Invitations and members: a link that works once and for a week, taken back by the owner, and the owner's
/// say over who is in a project and as what.
/// </summary>
public class SharingServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task AnAcceptedInvitation_MakesAMember_AndWorksOnce()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        var friendProjects = people.Friend.GetRequiredService<ProjectService>();
        var own = await friendProjects.CreateAsync("The friend's own", token);
        var timesChanged = 0;
        people.Friend.GetRequiredService<ChangeNotifier>().Changed += change => timesChanged += change == DataChange.Projects ? 1 : 0;

        var link = await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token);
        var preview = await friendSharing.GetInvitationAsync(link, token);
        var accepted = await friendSharing.AcceptAsync(link, token);

        preview.Should().Be(new InvitationPreview(people.ProjectId, "Allotment", people.OwnerUser.DisplayName, ProjectRole.Editor, false));
        accepted.Should().Be(people.ProjectId);
        timesChanged.Should().Be(1);
        (await friendProjects.GetBoardAsync(null, token)).Where(project => !project.IsInbox).Select(project => project.Id).Should().Equal(own.Id, people.ProjectId);
        (await friendProjects.GetAsync(people.ProjectId, token))!.Role.Should().Be(ProjectRole.Editor);

        var (stranger, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = stranger;

        (await stranger.GetRequiredService<SharingService>().GetInvitationAsync(link, token)).Should().BeNull();
        (await stranger.GetRequiredService<SharingService>().AcceptAsync(link, token)).Should().BeNull();
        (await friendSharing.AcceptAsync(link, token)).Should().BeNull();
        (await ownerSharing.GetSharingAsync(people.ProjectId, token))!.Invitations.Should().BeEmpty();
    }

    [Fact]
    public async Task TheLinksToken_IsNotStored()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);

        var link = await people.Owner.GetRequiredService<SharingService>().InviteAsync(people.ProjectId, ProjectRole.Viewer, token);
        var second = await people.Owner.GetRequiredService<SharingService>().InviteAsync(people.ProjectId, ProjectRole.Viewer, token);

        await using var context = database.CreateContext();
        var stored = await context.ProjectInvitations.Where(invitation => invitation.ProjectId == people.ProjectId).OrderBy(invitation => invitation.Id).ToListAsync(token);

        link.Should().NotBe(second).And.HaveLength(43).And.MatchRegex("^[A-Za-z0-9_-]+$");
        stored.Should().HaveCount(2);
        stored[0].TokenHash.Should().HaveCount(32).And.NotEqual(stored[1].TokenHash);
        stored[0].TokenHash.Should().NotEqual(System.Text.Encoding.UTF8.GetBytes(link)[..32]);
        stored[0].ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task AnInvitationPastItsTime_OrTakenBack_DoesNotWork()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        var old = await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token);
        var takenBack = await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token);
        var invitations = (await ownerSharing.GetSharingAsync(people.ProjectId, token))!.Invitations;

        await using (var context = database.CreateContext())
        {
            await context.ProjectInvitations.Where(invitation => invitation.Id == invitations[0].Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(invitation => invitation.ExpiresAt, DateTime.UtcNow.AddMinutes(-1)), token);
        }

        // Only the owner takes one back.
        await friendSharing.RevokeAsync(invitations[1].Id, token);
        (await friendSharing.GetInvitationAsync(takenBack, token)).Should().NotBeNull();

        await ownerSharing.RevokeAsync(invitations[1].Id, token);

        (await friendSharing.GetInvitationAsync(old, token)).Should().BeNull();
        (await friendSharing.AcceptAsync(old, token)).Should().BeNull();
        (await friendSharing.GetInvitationAsync(takenBack, token)).Should().BeNull();
        (await friendSharing.AcceptAsync(takenBack, token)).Should().BeNull();
        (await friendSharing.GetInvitationAsync("no-such-link", token)).Should().BeNull();
        (await friendSharing.GetInvitationAsync(" ", token)).Should().BeNull();
        (await ownerSharing.GetSharingAsync(people.ProjectId, token))!.Invitations.Should().BeEmpty();
        (await people.Friend.GetRequiredService<ProjectService>().GetAsync(people.ProjectId, token)).Should().BeNull();
    }

    [Fact]
    public async Task SomebodyAlreadyInTheProject_UsesNoInvitationUp()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        await friendSharing.AcceptAsync(await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Viewer, token), token);
        var link = await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token);

        (await ownerSharing.GetInvitationAsync(link, token))!.IsMember.Should().BeTrue();
        (await friendSharing.GetInvitationAsync(link, token))!.IsMember.Should().BeTrue();
        (await ownerSharing.AcceptAsync(link, token)).Should().Be(people.ProjectId);
        (await friendSharing.AcceptAsync(link, token)).Should().Be(people.ProjectId);

        var sharing = await ownerSharing.GetSharingAsync(people.ProjectId, token);

        sharing!.Invitations.Should().ContainSingle();
        sharing.Members.Should().ContainSingle().Which.Role.Should().Be(ProjectRole.Viewer);
    }

    [Fact]
    public async Task OnlyTheOwnerInvites_AndNeverToTheInbox()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        await friendSharing.AcceptAsync(await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token), token);

        await using var context = database.CreateContext();
        var inboxId = await context.Projects.Where(project => project.OwnerId == people.OwnerUser.Id && project.IsInbox).Select(project => project.Id).SingleAsync(token);

        var byAMember = () => friendSharing.InviteAsync(people.ProjectId, ProjectRole.Viewer, token);
        var toTheInbox = () => ownerSharing.InviteAsync(inboxId, ProjectRole.Viewer, token);
        var asAnOwner = () => ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Owner, token);

        await byAMember.Should().ThrowAsync<InvalidOperationException>();
        await toTheInbox.Should().ThrowAsync<InvalidOperationException>();
        await asAnOwner.Should().ThrowAsync<ArgumentOutOfRangeException>();
        (await ownerSharing.GetSharingAsync(inboxId, token)).Should().BeNull();
    }

    [Fact]
    public async Task TheMembers_AreSeenByEveryMember_AndTheInvitationsByTheOwnerAlone()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        await friendSharing.AcceptAsync(await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Viewer, token), token);
        await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token);
        var (stranger, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = stranger;

        var forOwner = await ownerSharing.GetSharingAsync(people.ProjectId, token);
        var forFriend = await friendSharing.GetSharingAsync(people.ProjectId, token);

        forOwner!.Project.Role.Should().Be(ProjectRole.Owner);
        forOwner.Invitations.Should().ContainSingle().Which.Role.Should().Be(ProjectRole.Editor);
        forOwner.Members.Should().ContainSingle().Which.User!.DisplayName.Should().Be(people.FriendUser.DisplayName);
        forFriend!.Project.Role.Should().Be(ProjectRole.Viewer);
        forFriend.Project.Owner!.DisplayName.Should().Be(people.OwnerUser.DisplayName);
        forFriend.Members.Should().ContainSingle().Which.UserId.Should().Be(people.FriendUser.Id);
        forFriend.Invitations.Should().BeEmpty();
        (await stranger.GetRequiredService<SharingService>().GetSharingAsync(people.ProjectId, token)).Should().BeNull();
    }

    [Fact]
    public async Task TheOwner_ChangesAMembersRole_AndTakesAMemberOut()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        var friendProjects = people.Friend.GetRequiredService<ProjectService>();
        await friendSharing.AcceptAsync(await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Viewer, token), token);

        // A member changes nobody's role, their own included, and takes nobody out.
        await friendSharing.SetRoleAsync(people.ProjectId, people.FriendUser.Id, ProjectRole.Editor, token);
        (await friendProjects.GetAsync(people.ProjectId, token))!.Role.Should().Be(ProjectRole.Viewer);

        await ownerSharing.SetRoleAsync(people.ProjectId, people.FriendUser.Id, ProjectRole.Editor, token);
        (await friendProjects.GetAsync(people.ProjectId, token))!.Role.Should().Be(ProjectRole.Editor);

        var added = await people.Friend.GetRequiredService<ItemService>().CaptureAsync("Bring the ladder", people.ProjectId, token);
        var (stranger, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = stranger;
        await stranger.GetRequiredService<SharingService>().RemoveAsync(people.ProjectId, people.FriendUser.Id, token);
        (await friendProjects.GetAsync(people.ProjectId, token)).Should().NotBeNull();

        await ownerSharing.RemoveAsync(people.ProjectId, people.FriendUser.Id, token);

        (await friendProjects.GetAsync(people.ProjectId, token)).Should().BeNull();
        (await people.Friend.GetRequiredService<ItemService>().GetAsync(added.Id, token)).Should().BeNull();
        (await people.Owner.GetRequiredService<ItemService>().GetAsync(added.Id, token)).Should().NotBeNull();
        (await ownerSharing.GetSharingAsync(people.ProjectId, token))!.Members.Should().BeEmpty();
    }

    [Fact]
    public async Task AMemberWhoLeaves_LosesTheProject_AlsoInTheirViews()
    {
        var token = TestContext.Current.CancellationToken;
        await using var people = await CreatePeopleAsync(token);
        var ownerSharing = people.Owner.GetRequiredService<SharingService>();
        var friendSharing = people.Friend.GetRequiredService<SharingService>();
        var friendProjects = people.Friend.GetRequiredService<ProjectService>();
        var friendViews = people.Friend.GetRequiredService<ViewService>();
        await friendSharing.AcceptAsync(await ownerSharing.InviteAsync(people.ProjectId, ProjectRole.Editor, token), token);
        var own = await friendProjects.CreateAsync("The friend's own", token);
        var view = await friendViews.CreateAsync("Together", token);
        await friendViews.SetProjectAsync(view.Id, people.ProjectId, true, token);
        await friendViews.SetProjectAsync(view.Id, own.Id, true, token);
        var ownerView = await people.Owner.GetRequiredService<ViewService>().CreateAsync("Outside", token);
        await people.Owner.GetRequiredService<ViewService>().SetProjectAsync(ownerView.Id, people.ProjectId, true, token);
        var timesChanged = 0;
        people.Friend.GetRequiredService<ChangeNotifier>().Changed += change => timesChanged += change == DataChange.Projects ? 1 : 0;

        // The owner has nothing to leave.
        await ownerSharing.LeaveAsync(people.ProjectId, token);
        await friendSharing.LeaveAsync(people.ProjectId, token);

        timesChanged.Should().Be(1);
        (await friendProjects.GetProjectsAsync(token)).Select(project => project.Id).Should().Equal(own.Id);
        (await friendViews.GetViewsAsync(token)).Should().ContainSingle().Which.Projects.Select(project => project.Id).Should().Equal(own.Id);
        (await people.Owner.GetRequiredService<ProjectService>().GetAsync(people.ProjectId, token)).Should().NotBeNull();
        (await people.Owner.GetRequiredService<ViewService>().GetViewsAsync(token)).Should().ContainSingle().Which.Projects.Should().ContainSingle();
    }

    // An owner with a project, and a friend it is not shared with yet.
    private async Task<People> CreatePeopleAsync(CancellationToken token)
    {
        var (owner, ownerUser) = await database.CreateServicesForNewUserAsync(token);
        var (friend, friendUser) = await database.CreateServicesForNewUserAsync(token);
        var project = await owner.GetRequiredService<ProjectService>().CreateAsync("Allotment", token);

        return new People(owner, friend, ownerUser, friendUser, project.Id);
    }

    private sealed record People(ServiceProvider Owner, ServiceProvider Friend, User OwnerUser, User FriendUser, int ProjectId) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Owner.DisposeAsync();
            await Friend.DisposeAsync();
        }
    }
}