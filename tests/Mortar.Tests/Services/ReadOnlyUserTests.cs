using System.Reflection;
using System.Text;

namespace Mortar.Tests.Services;

/// <summary>
/// A read-only user, the demo's, can change nothing. Every public method of a service that is not a query has
/// a call here, and a method without one fails <see cref="EveryChangingMethod_HasACallHere"/>, so a new method
/// cannot forget the guard unnoticed.
/// </summary>
public class ReadOnlyUserTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly Type[] _services = [typeof(ItemService), typeof(ItemPlacementService), typeof(ProjectService), typeof(LabelService), typeof(ViewService), typeof(UserSettingsService), typeof(SharingService), typeof(AccountService), typeof(ItemTransferService), typeof(CardArrangementService), typeof(SubtaskService)];

    // The arrangement the seed's user has, of all the cards in two columns, and one the user has not.
    private static readonly ArrangementKey _arranged = new(null, 2);
    private static readonly ArrangementKey _notArranged = new(null, 3);

    // One call per changing method, each of which changes something for an ordinary user.
    private static readonly Dictionary<string, Func<Seed, IServiceProvider, CancellationToken, Task>> _calls = new()
    {
        ["ItemService.CaptureAsync(String, CancellationToken)"] = (_, services, token) => services.GetRequiredService<ItemService>().CaptureAsync("New", token),
        ["ItemService.CaptureAsync(String, Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().CaptureAsync("New", seed.GardenId, token),
        ["ItemService.SaveTextAsync(ItemTextEdit, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SaveTextAsync(new ItemTextEdit(seed.InboxItemId, new TextEdit("Sort the post", "Changed"), new TextEdit("", "Notes")), token),
        ["ItemService.SetDoneAsync(Int32, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SetDoneAsync(seed.InboxItemId, true, token),
        ["ItemService.SetDoneAsync(IReadOnlyCollection`1, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SetDoneAsync([seed.InboxItemId, seed.GardenItemId], true, token),
        ["ItemService.SetStarredAsync(Int32, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SetStarredAsync(seed.InboxItemId, true, token),
        ["ItemService.SetStarredAsync(IReadOnlyCollection`1, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SetStarredAsync([seed.InboxItemId, seed.GardenItemId], true, token),
        ["ItemService.SetArchivedAsync(Int32, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SetArchivedAsync(seed.InboxItemId, true, token),
        ["ItemService.SetArchivedAsync(IReadOnlyCollection`1, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().SetArchivedAsync([seed.InboxItemId, seed.GardenItemId], true, token),
        ["ItemService.DeleteAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().DeleteAsync(seed.InboxItemId, token),
        ["ItemService.DeleteAsync(IReadOnlyCollection`1, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemService>().DeleteAsync([seed.InboxItemId, seed.GardenItemId], token),
        ["SubtaskService.AddAsync(Int32, String, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SubtaskService>().AddAsync(seed.InboxItemId, "New", token),
        ["SubtaskService.MoveUnderAsync(Int32, Int32, Nullable`1, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SubtaskService>().MoveUnderAsync(seed.SubtaskId, seed.InboxItemId, null, token),
        ["SubtaskService.MakeItemAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SubtaskService>().MakeItemAsync(seed.SubtaskId, token),
        ["SubtaskService.DeleteAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SubtaskService>().DeleteAsync(seed.SubtaskId, token),
        ["ItemPlacementService.AddToProjectAsync(IReadOnlyCollection`1, Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemPlacementService>().AddToProjectAsync([seed.InboxItemId, seed.GardenItemId], seed.ShedId, token),
        ["ItemPlacementService.SetInProjectAsync(Int32, Int32, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemPlacementService>().SetInProjectAsync(seed.GardenItemId, seed.GardenId, false, token),
        ["ItemPlacementService.MoveToProjectAsync(Int32, Int32, Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemPlacementService>().MoveToProjectAsync(seed.GardenItemId, seed.GardenId, seed.ShedId, token),
        ["ItemPlacementService.SetLabelAsync(Int32, Int32, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemPlacementService>().SetLabelAsync(seed.GardenItemId, seed.LabelId, true, token),
        ["ItemPlacementService.AddLabelByNameAsync(Int32, String, Colour, Nullable`1, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ItemPlacementService>().AddLabelByNameAsync(seed.GardenItemId, "autumn", Colour.Plane, seed.GardenId, token),
        ["ProjectService.CreateAsync(String, CancellationToken)"] = (_, services, token) => services.GetRequiredService<ProjectService>().CreateAsync("New", token),
        ["ProjectService.RenameAsync(Int32, String, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ProjectService>().RenameAsync(seed.GardenId, "Changed", token),
        ["ProjectService.SetColourAsync(Int32, Nullable`1, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ProjectService>().SetColourAsync(seed.GardenId, Colour.Sky, token),
        ["ProjectService.DeleteAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ProjectService>().DeleteAsync(seed.GardenId, token),
        ["CardArrangementService.MoveOntoAsync(ArrangementKey, Int32, Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<CardArrangementService>().MoveOntoAsync(_notArranged, seed.ShedId, seed.GardenId, token),
        ["CardArrangementService.MoveToEndAsync(ArrangementKey, Int32, Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<CardArrangementService>().MoveToEndAsync(_arranged, seed.ShedId, 1, token),
        ["CardArrangementService.MoveAsync(ArrangementKey, Int32, CardDirection, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<CardArrangementService>().MoveAsync(_arranged, seed.ShedId, CardDirection.Left, token),
        ["CardArrangementService.ResetAsync(ArrangementKey, CancellationToken)"] = (_, services, token) => services.GetRequiredService<CardArrangementService>().ResetAsync(_arranged, token),
        ["LabelService.CreateAsync(Nullable`1, String, Colour, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<LabelService>().CreateAsync(seed.GardenId, "new", Colour.Sky, token),
        ["LabelService.RenameAsync(Int32, String, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<LabelService>().RenameAsync(seed.LabelId, "changed", token),
        ["LabelService.SetColourAsync(Int32, Colour, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<LabelService>().SetColourAsync(seed.LabelId, Colour.Ivy, token),
        ["LabelService.DeleteAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<LabelService>().DeleteAsync(seed.LabelId, token),
        ["ViewService.CreateAsync(String, CancellationToken)"] = (_, services, token) => services.GetRequiredService<ViewService>().CreateAsync("New", token),
        ["ViewService.RenameAsync(Int32, String, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ViewService>().RenameAsync(seed.ViewId, "Changed", token),
        ["ViewService.DeleteAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ViewService>().DeleteAsync(seed.ViewId, token),
        ["ViewService.SetProjectAsync(Int32, Int32, Boolean, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<ViewService>().SetProjectAsync(seed.ViewId, seed.ShedId, true, token),
        ["UserSettingsService.SetPrimaryColourAsync(Nullable`1, CancellationToken)"] = (_, services, token) => services.GetRequiredService<UserSettingsService>().SetPrimaryColourAsync(Colour.Sky, token),
        ["UserSettingsService.SetCardLabelsAsync(CardLabelDisplay, CancellationToken)"] = (_, services, token) => services.GetRequiredService<UserSettingsService>().SetCardLabelsAsync(CardLabelDisplay.Dots, token),
        ["UserSettingsService.SetCardLayoutAsync(CardLayout, CancellationToken)"] = (_, services, token) => services.GetRequiredService<UserSettingsService>().SetCardLayoutAsync(CardLayout.Narrow, token),
        ["UserSettingsService.SetViewCardLayoutAsync(Int32, CardLayout, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<UserSettingsService>().SetViewCardLayoutAsync(seed.ViewId, CardLayout.Wide, token),
        ["UserSettingsService.SetDensityAsync(Density, CancellationToken)"] = (_, services, token) => services.GetRequiredService<UserSettingsService>().SetDensityAsync(Density.Compact, token),
        ["UserSettingsService.SetSeasonAsync(Season, Boolean, CancellationToken)"] = (_, services, token) => services.GetRequiredService<UserSettingsService>().SetSeasonAsync(Season.Spring, true, token),
        ["UserSettingsService.SetCardsViewAsync(Nullable`1, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<UserSettingsService>().SetCardsViewAsync(seed.ViewId, token),
        ["SharingService.InviteAsync(Int32, ProjectRole, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SharingService>().InviteAsync(seed.GardenId, ProjectRole.Editor, token),
        ["SharingService.RevokeAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SharingService>().RevokeAsync(seed.InvitationId, token),
        ["SharingService.AcceptAsync(String, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SharingService>().AcceptAsync(seed.FriendToken, token),
        ["SharingService.SetRoleAsync(Int32, Int32, ProjectRole, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SharingService>().SetRoleAsync(seed.GardenId, seed.FriendId, ProjectRole.Editor, token),
        ["SharingService.RemoveAsync(Int32, Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SharingService>().RemoveAsync(seed.GardenId, seed.FriendId, token),
        ["SharingService.LeaveAsync(Int32, CancellationToken)"] = (seed, services, token) => services.GetRequiredService<SharingService>().LeaveAsync(seed.SharedId, token),
        ["ItemTransferService.ImportAsync(String, CancellationToken)"] = (_, services, token) => services.GetRequiredService<ItemTransferService>().ImportAsync("Title\r\nImported", token),
        ["AccountService.DeleteDataAsync(CancellationToken)"] = (_, services, token) => services.GetRequiredService<AccountService>().DeleteDataAsync(token),
        ["AccountService.DeleteAccountAsync(CancellationToken)"] = (_, services, token) => services.GetRequiredService<AccountService>().DeleteAccountAsync(token)
    };

    public static TheoryData<string> Calls => [.. _calls.Keys];

    [Fact]
    public void EveryChangingMethod_HasACallHere()
    {
        var changingMethods = _services
            .SelectMany(service => service.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => !method.IsSpecialName && !method.Name.StartsWith("Get", StringComparison.Ordinal))
            .Select(method => $"{method.DeclaringType!.Name}.{method.Name}({string.Join(", ", method.GetParameters().Select(parameter => parameter.ParameterType.Name))})");

        changingMethods.Should().BeEquivalentTo(_calls.Keys, "a method that changes something needs a call in ReadOnlyUserTests, which proves a read-only user cannot use it");
    }

    // The list above is written by hand. A registered service that works for the signed-in user is given
    // CurrentUser, so one that also has a method that is no query belongs on the list, whoever adds it.
    [Fact]
    public void EveryServiceThatChangesSomethingForItsUser_IsOnTheList()
    {
        var changingServices = new ServiceCollection()
            .AddMortarServices("Server=never-opened")
            .Select(descriptor => descriptor.ImplementationType ?? descriptor.ServiceType)
            .Where(type => type.Assembly == typeof(ItemService).Assembly)
            .Where(type => type.GetConstructors().Any(constructor => constructor.GetParameters().Any(parameter => parameter.ParameterType == typeof(CurrentUser))))
            .Where(type => type
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Any(method => !method.IsSpecialName && !method.Name.StartsWith("Get", StringComparison.Ordinal)));

        changingServices.Should().BeEquivalentTo(_services, "a service that changes something for its user joins the list of ReadOnlyUserTests, so its methods are found");
    }

    [Theory]
    [MemberData(nameof(Calls))]
    public async Task ForAReadOnlyUser_TheCallChangesNothing(string call)
    {
        var token = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(token);
        await using var services = database.CreateServicesFor(seed.User, isReadOnly: true);
        var before = await SnapshotAsync(seed.User.Id, token);
        var refusals = 0;
        services.GetRequiredService<CurrentUser>().ChangeRefused += () => refusals++;

        var act = () => _calls[call](seed, services, token);

        // A method that returns what it creates cannot quietly do nothing, so it throws; every other one returns.
        if (call.Contains(".CreateAsync(", StringComparison.Ordinal) || call.Contains(".CaptureAsync(", StringComparison.Ordinal) || call.Contains(".InviteAsync(", StringComparison.Ordinal))
        {
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*read only*");
        }
        else
        {
            await act.Should().NotThrowAsync();
        }

        refusals.Should().Be(1);
        (await SnapshotAsync(seed.User.Id, token)).Should().Be(before);
    }

    // Without this a call that changes nothing for anybody would pass the test above and prove nothing.
    [Theory]
    [MemberData(nameof(Calls))]
    public async Task ForAnOrdinaryUser_TheSameCallChangesSomething(string call)
    {
        var token = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(token);
        await using var services = database.CreateServicesFor(seed.User);
        var before = await SnapshotAsync(seed.User.Id, token);

        await _calls[call](seed, services, token);

        (await SnapshotAsync(seed.User.Id, token)).Should().NotBe(before);
    }

    // A page tells "nothing was stored" from "the item is gone" by the answer, so a read-only user's answer says which.
    [Fact]
    public async Task ForAReadOnlyUser_AChangeToAnItem_SaysThatTheUserIsReadOnly()
    {
        var token = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(token);
        await using var services = database.CreateServicesFor(seed.User, isReadOnly: true);
        var itemService = services.GetRequiredService<ItemService>();
        var placementService = services.GetRequiredService<ItemPlacementService>();

        (await itemService.SetDoneAsync(seed.InboxItemId, true, token)).Should().Be(new ItemDoneResult(ChangeOutcome.ReadOnly, seed.InboxItemId));
        (await itemService.SetStarredAsync(seed.InboxItemId, true, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await itemService.SetArchivedAsync(seed.InboxItemId, true, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await placementService.SetInProjectAsync(seed.InboxItemId, seed.GardenId, true, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await placementService.SetInProjectAsync(seed.GardenItemId, seed.GardenId, false, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await placementService.MoveToProjectAsync(seed.GardenItemId, seed.GardenId, seed.ShedId, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await placementService.SetLabelAsync(seed.GardenItemId, seed.LabelId, true, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await placementService.AddLabelByNameAsync(seed.GardenItemId, "autumn", Colour.Plane, seed.GardenId, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await itemService.SetDoneAsync([seed.InboxItemId, seed.GardenItemId], true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.ReadOnly));
        (await itemService.SetStarredAsync([seed.InboxItemId, seed.GardenItemId], true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.ReadOnly));
        (await itemService.SetArchivedAsync([seed.InboxItemId, seed.GardenItemId], true, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.ReadOnly));
        (await itemService.DeleteAsync(seed.InboxItemId, token)).Should().Be(ChangeOutcome.ReadOnly);
        (await itemService.DeleteAsync([seed.InboxItemId, seed.GardenItemId], token)).Should().Be(new ItemsChangeResult(ChangeOutcome.ReadOnly));
        (await placementService.AddToProjectAsync([seed.InboxItemId], seed.ShedId, token)).Should().Be(new ItemsChangeResult(ChangeOutcome.ReadOnly));
    }

    [Fact]
    public async Task IsReadOnly_FollowsTheSignedInUser()
    {
        var token = TestContext.Current.CancellationToken;
        var (ordinary, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = ordinary;
        await using var readOnly = database.CreateServicesFor(user, isReadOnly: true);

        ordinary.GetRequiredService<CurrentUser>().IsReadOnly.Should().BeFalse();
        readOnly.GetRequiredService<CurrentUser>().IsReadOnly.Should().BeTrue();
        readOnly.GetRequiredService<CurrentUser>().GetId().Should().Be(user.Id);
    }

    [Fact]
    public async Task AReadOnlyUser_StillReadsEverything()
    {
        var token = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(token);
        await using var services = database.CreateServicesFor(seed.User, isReadOnly: true);

        (await services.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().ContainSingle(item => item.Id == seed.InboxItemId);
        (await services.GetRequiredService<ProjectService>().GetProjectsAsync(token)).Should().Contain(project => project.Id == seed.GardenId);
        (await services.GetRequiredService<ViewService>().GetViewsAsync(token)).Should().ContainSingle(view => view.Id == seed.ViewId);
    }

    // A user with two projects, an item in the inbox and one in a project, which has a subtask, a label of that project and a view of it.
    // A friend is a viewer of the first project, which has an invitation too, and shares one project of their own
    // with the user and holds an invitation to another. In two columns the user put the shed's card above the
    // garden's, at the top of the second column, so it can still go left and to that column's end.
    private async Task<Seed> SeedAsync(CancellationToken token)
    {
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;

        var itemService = services.GetRequiredService<ItemService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var viewService = services.GetRequiredService<ViewService>();

        var garden = await projectService.CreateAsync("Garden", token);
        var shed = await projectService.CreateAsync("Shed", token);
        var inboxItem = await itemService.CaptureAsync("Sort the post", token);
        var gardenItem = await itemService.CaptureAsync("Plant bulbs", garden.Id, token);
        var subtask = await services.GetRequiredService<SubtaskService>().AddAsync(gardenItem.Id, "Buy the bulbs", token);
        var label = await services.GetRequiredService<LabelService>().CreateAsync(garden.Id, "autumn", Colour.Plane, token);
        var view = await viewService.CreateAsync("Outside", token);
        await viewService.SetProjectAsync(view.Id, garden.Id, true, token);

        var (friendServices, friend) = await database.CreateServicesForNewUserAsync(token);
        await using var friendDisposal = friendServices;

        var allotment = await friendServices.GetRequiredService<ProjectService>().CreateAsync("Allotment", token);
        var orchard = await friendServices.GetRequiredService<ProjectService>().CreateAsync("Orchard", token);
        var friendToken = await friendServices.GetRequiredService<SharingService>().InviteAsync(orchard.Id, ProjectRole.Viewer, token);
        await services.GetRequiredService<SharingService>().InviteAsync(garden.Id, ProjectRole.Viewer, token);

        await database.AddMemberAsync(garden.Id, friend.Id, ProjectRole.Viewer, token);
        await database.AddMemberAsync(allotment.Id, user.Id, ProjectRole.Viewer, token);
        await services.GetRequiredService<CardArrangementService>().MoveOntoAsync(_arranged, shed.Id, garden.Id, token);

        await using var context = database.CreateContext();

        var invitationId = await context.ProjectInvitations.Where(invitation => invitation.ProjectId == garden.Id).Select(invitation => invitation.Id).SingleAsync(token);

        return new Seed(user, garden.Id, shed.Id, inboxItem.Id, gardenItem.Id, label.Id, view.Id, friend.Id, invitationId, friendToken, allotment.Id, subtask!.Id);
    }

    // Everything the user owns, with who the user shares with, as text: two snapshots are equal only when no row of theirs differs.
    private async Task<string> SnapshotAsync(int userId, CancellationToken token)
    {
        await using var context = database.CreateContext();

        var user = await context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, token);
        var projects = await context.Projects.AsNoTracking().Include(project => project.Labels).Where(project => project.OwnerId == userId).OrderBy(project => project.Id).ToListAsync(token);
        var items = await context.Items.AsNoTracking().Include(item => item.Placements).ThenInclude(placement => placement.Labels).Include(item => item.Stars).AsSplitQuery().Where(item => item.OwnerId == userId).OrderBy(item => item.Id).ToListAsync(token);
        var views = await context.Views.AsNoTracking().Include(view => view.Projects).Where(view => view.OwnerId == userId).OrderBy(view => view.Id).ToListAsync(token);
        var members = await context.ProjectMembers.AsNoTracking().Where(member => member.UserId == userId || member.Project!.OwnerId == userId).OrderBy(member => member.ProjectId).ThenBy(member => member.UserId).ToListAsync(token);
        var invitationIds = await context.ProjectInvitations.Where(invitation => invitation.Project!.OwnerId == userId).OrderBy(invitation => invitation.Id).Select(invitation => invitation.Id).ToListAsync(token);
        var arrangements = await context.CardArrangements.AsNoTracking().Where(arrangement => arrangement.UserId == userId).OrderBy(arrangement => arrangement.Id).ToListAsync(token);

        var snapshot = new StringBuilder();
        snapshot.AppendLine(user is null ? "no user" : $"settings {user.Settings.PrimaryColour} {user.Settings.CardLabels} {user.Settings.CardLayout} {user.Settings.CardsViewId} {user.Settings.Density} {user.Settings.Season} {user.Settings.ReduceMotion} [{string.Join(", ", (user.Settings.ViewCardLayouts ?? []).Select(own => $"{own.ViewId}:{own.Layout}"))}]");

        foreach (var project in projects)
        {
            var labels = project.Labels.OrderBy(label => label.Id).Select(label => $"{label.Id}:{label.Name}:{label.Colour}");
            snapshot.AppendLine($"project {project.Id} {project.Name} {project.Colour} [{string.Join(", ", labels)}]");
        }

        foreach (var item in items)
        {
            var projectIds = string.Join(", ", item.Placements.Select(placement => placement.ProjectId).Order());
            var labelIds = string.Join(", ", item.Placements.SelectMany(placement => placement.Labels).Select(use => $"{use.ProjectId}:{use.LabelId}").Order());
            snapshot.AppendLine($"item {item.Id} {item.Title} | {item.Body} | {item.DoneAt:O} {item.Stars.Count} {item.ArchivedAt:O} {item.UpdatedAt:O} [{projectIds}] [{labelIds}]");
        }

        foreach (var view in views)
        {
            snapshot.AppendLine($"view {view.Id} {view.Name} [{string.Join(", ", view.Projects.Select(project => project.Id).Order())}]");
        }

        foreach (var member in members)
        {
            snapshot.AppendLine($"member {member.ProjectId} {member.UserId} {member.Role}");
        }

        foreach (var arrangement in arrangements)
        {
            snapshot.AppendLine($"arrangement {arrangement.Id} {arrangement.ViewId} {arrangement.ColumnCount} {arrangement.Columns}");
        }

        snapshot.AppendLine($"invitations [{string.Join(", ", invitationIds)}]");

        return snapshot.ToString();
    }

    private sealed record Seed(User User, int GardenId, int ShedId, int InboxItemId, int GardenItemId, int LabelId, int ViewId, int FriendId, int InvitationId, string FriendToken, int SharedId, int SubtaskId);
}