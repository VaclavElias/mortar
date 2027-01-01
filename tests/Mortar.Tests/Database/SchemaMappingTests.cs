using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Mortar.Tests.Database;

/// <summary>
/// Proves that the hand-written scripts and the EF Core model describe the same database.
/// </summary>
public class SchemaMappingTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _now = new(2026, 12, 5, 10, 30, 0, 123, DateTimeKind.Utc);

    [Fact]
    public async Task Scripts_RecordTheirVersion()
    {
        var version = await database.ScalarAsync<int>("SELECT MAX(Version) FROM dbo.SchemaVersions");

        version.Should().Be(DatabaseFixture.LatestVersion);
    }

    [Fact]
    public async Task EveryEntity_IsWrittenAndReadBack()
    {
        var token = TestContext.Current.CancellationToken;
        int itemId;

        await using (var context = database.CreateContext())
        {
            var user = NewUser("mapping");
            user.Settings.PrimaryColour = Colour.Sky;
            user.Logins.Add(new UserLogin { Provider = "google", ProviderKey = Guid.NewGuid().ToString("N") });

            var inbox = new Project { Name = "Inbox", IsInbox = true, CreatedAt = _now };
            var home = new Project { Name = "Home", Colour = Colour.Park, CreatedAt = _now };
            var urgent = new Label { Name = "urgent", Colour = Colour.Ivy };
            home.Labels.Add(urgent);
            user.Projects.AddRange([inbox, home]);

            var friend = NewUser("friend");
            home.Members.Add(new ProjectMember { User = friend, Role = ProjectRole.Editor, AddedAt = _now });

            var item = new Item { Owner = user, CreatedBy = friend, Title = "Renew the car insurance", Body = "Before **March**.", DoneAt = _now.AddHours(2), CreatedAt = _now, UpdatedAt = _now };
            // A placement is told its project alone: the item and the owner both come from what it hangs on.
            var inHome = new ItemProject { Project = home };
            inHome.Labels.Add(new ItemProjectLabel { Label = urgent });
            item.Placements.AddRange([new ItemProject { Project = inbox }, inHome]);
            item.Stars.Add(new ItemStar { User = friend });

            var personal = new View { Owner = user, Name = "Personal" };
            personal.Projects.Add(home);

            var invitation = new ProjectInvitation { Project = home, TokenHash = Enumerable.Range(1, 32).Select(number => (byte)number).ToArray(), Role = ProjectRole.Viewer, CreatedAt = _now, ExpiresAt = _now.AddDays(7) };

            context.AddRange(user, friend, item, personal, invitation);
            await context.SaveChangesAsync(token);

            itemId = item.Id;
        }

        await using (var context = database.CreateContext())
        {
            var item = await context.Items
                .Include(i => i.Owner!).ThenInclude(u => u.Logins)
                .Include(i => i.CreatedBy)
                .Include(i => i.Placements).ThenInclude(p => p.Project!).ThenInclude(p => p.Members).ThenInclude(m => m.User)
                .Include(i => i.Placements).ThenInclude(p => p.Project!).ThenInclude(p => p.Labels)
                .Include(i => i.Placements).ThenInclude(p => p.Project!).ThenInclude(p => p.Views)
                .Include(i => i.Placements).ThenInclude(p => p.Labels).ThenInclude(use => use.Label)
                .Include(i => i.Stars).ThenInclude(s => s.User)
                .AsSplitQuery()
                .SingleAsync(i => i.Id == itemId, token);

            item.Title.Should().Be("Renew the car insurance");
            item.Body.Should().Be("Before **March**.");
            item.Stars.Should().ContainSingle().Which.User!.Email.Should().Be("friend@example.com");
            item.DoneAt.Should().Be(_now.AddHours(2));
            item.DoneAt.GetValueOrDefault().Kind.Should().Be(DateTimeKind.Utc);
            item.ArchivedAt.Should().BeNull();
            item.CreatedAt.Should().Be(_now);
            item.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
            item.Owner!.Email.Should().Be("mapping@example.com");
            item.Owner.Logins.Should().ContainSingle(l => l.Provider == "google");
            item.Owner.Settings.PrimaryColour.Should().Be(Colour.Sky);
            item.CreatedBy!.Email.Should().Be("friend@example.com");

            // The item is in two projects of its owner's, and carries a label where the label's project holds it.
            var inInbox = item.Placements.Single(p => p.Project!.Name == "Inbox");
            var inHome = item.Placements.Single(p => p.Project!.Name == "Home");
            item.Placements.Should().HaveCount(2).And.OnlyContain(p => p.OwnerId == item.OwnerId && p.Project!.OwnerId == item.OwnerId);
            inInbox.Labels.Should().BeEmpty();
            inInbox.Project!.Colour.Should().BeNull();
            inInbox.Project.Members.Should().BeEmpty();
            inHome.Labels.Should().ContainSingle().Which.Should().Match<ItemProjectLabel>(use => use.ProjectId == inHome.ProjectId && use.Label!.Name == "urgent" && use.Label.Colour == Colour.Ivy);
            inHome.Project!.Labels.Should().ContainSingle(l => l.Name == "urgent");
            inHome.Project.Colour.Should().Be(Colour.Park);
            inHome.Project.Views.Should().ContainSingle(v => v.Name == "Personal");

            var member = inHome.Project.Members.Should().ContainSingle().Subject;
            member.User!.Email.Should().Be("friend@example.com");
            member.Role.Should().Be(ProjectRole.Editor);
            member.AddedAt.Should().Be(_now);

            var invitation = await context.ProjectInvitations.Include(i => i.Project).SingleAsync(i => i.Project!.OwnerId == item.OwnerId, token);
            invitation.Project!.Name.Should().Be("Home");
            invitation.TokenHash.Should().Equal(Enumerable.Range(1, 32).Select(number => (byte)number));
            invitation.Role.Should().Be(ProjectRole.Viewer);
            invitation.ExpiresAt.Should().Be(_now.AddDays(7));

            // The database gives the row its version, a new one with every write, and it is read back after a save.
            var version = item.Version;
            item.ArchivedAt = _now.AddDays(1);
            await context.SaveChangesAsync(token);

            version.Should().HaveCount(8);
            item.Version.Should().HaveCount(8).And.NotEqual(version);
        }
    }

    [Fact]
    public async Task ACardArrangement_IsWrittenAndReadBack_AndAWriteThatReadAnOlderVersionIsRefused()
    {
        var token = TestContext.Current.CancellationToken;
        int userId, viewId;

        await using (var context = database.CreateContext())
        {
            var user = NewUser("arranger");
            var personal = new View { Owner = user, Name = "Personal" };
            context.AddRange(user, personal);
            await context.SaveChangesAsync(token);

            (userId, viewId) = (user.Id, personal.Id);

            // The default order, an arrangement of all the cards and one of the view, each for a number of columns.
            context.CardArrangements.AddRange(
                new CardArrangement { UserId = userId, Columns = "[[1,3,2]]", ChangedAt = _now },
                new CardArrangement { UserId = userId, ColumnCount = 4, Columns = "[[1,7],[3],[],[9]]", ChangedAt = _now.AddMinutes(1) },
                new CardArrangement { UserId = userId, ViewId = viewId, ColumnCount = 4, Columns = "[[3],[1]]", ChangedAt = _now.AddMinutes(2) });
            await context.SaveChangesAsync(token);
        }

        await using (var first = database.CreateContext())
        await using (var second = database.CreateContext())
        {
            var stored = await first.CardArrangements.Where(arrangement => arrangement.UserId == userId).OrderBy(arrangement => arrangement.ChangedAt).ToListAsync(token);

            stored.Select(arrangement => (arrangement.ViewId, arrangement.ColumnCount, arrangement.Columns)).Should().Equal(
                (null, null, "[[1,3,2]]"),
                (null, 4, "[[1,7],[3],[],[9]]"),
                (viewId, 4, "[[3],[1]]"));
            stored[1].ChangedAt.Should().Be(_now.AddMinutes(1));
            stored[1].ChangedAt.Kind.Should().Be(DateTimeKind.Utc);
            stored.Should().AllSatisfy(arrangement => arrangement.Version.Should().HaveCount(8));

            // Two windows read the same arrangement; the second to write is refused, since its move was applied
            // to cards that are not where it read them any more.
            var other = await second.CardArrangements.SingleAsync(arrangement => arrangement.Id == stored[1].Id, token);
            var version = stored[1].Version;
            stored[1].Columns = "[[7,1],[3],[],[9]]";
            await first.SaveChangesAsync(token);
            other.Columns = "[[1,7],[],[3],[9]]";
            var late = () => second.SaveChangesAsync(token);

            stored[1].Version.Should().NotEqual(version);
            await late.Should().ThrowAsync<DbUpdateConcurrencyException>();
        }

        await using (var context = database.CreateContext())
        {
            // A view takes its arrangements with it, and leaves those of all the cards.
            await context.Views.Where(view => view.Id == viewId).ExecuteDeleteAsync(token);

            (await context.CardArrangements.Where(arrangement => arrangement.UserId == userId).Select(arrangement => arrangement.Columns).ToListAsync(token))
                .Should().BeEquivalentTo("[[1,3,2]]", "[[7,1],[3],[],[9]]");
        }
    }

    [Theory]
    [InlineData(null, 4, "UX_CardArrangements_UserId_ViewId_ColumnCount")]
    [InlineData(null, null, "UX_CardArrangements_UserId_ViewId_ColumnCount")]
    [InlineData(null, 13, "CK_CardArrangements_ColumnCount")]
    [InlineData(null, 0, "CK_CardArrangements_ColumnCount")]
    public async Task ASecondArrangementOfTheSameCards_OrOneForNoColumns_IsRefused(int? viewId, int? columnCount, string constraint)
    {
        var token = TestContext.Current.CancellationToken;

        await using var context = database.CreateContext();
        var user = NewUser($"twice-{Guid.NewGuid():N}");
        context.Add(user);
        await context.SaveChangesAsync(token);

        context.CardArrangements.AddRange(
            new CardArrangement { UserId = user.Id, Columns = "[[1]]", ChangedAt = _now },
            new CardArrangement { UserId = user.Id, ColumnCount = 4, Columns = "[[1]]", ChangedAt = _now });
        await context.SaveChangesAsync(token);

        context.CardArrangements.Add(new CardArrangement { UserId = user.Id, ViewId = viewId, ColumnCount = columnCount, Columns = "[[1]]", ChangedAt = _now });
        var act = () => context.SaveChangesAsync(token);

        (await act.Should().ThrowAsync<DbUpdateException>()).WithInnerException<SqlException>().WithMessage($"*{constraint}*");
    }

    [Fact]
    public async Task ADefaultOrderOfAView_IsRefused()
    {
        var token = TestContext.Current.CancellationToken;

        await using var context = database.CreateContext();
        var user = NewUser("view-default");
        var personal = new View { Owner = user, Name = "Personal" };
        context.AddRange(user, personal);
        await context.SaveChangesAsync(token);

        context.CardArrangements.Add(new CardArrangement { UserId = user.Id, ViewId = personal.Id, Columns = "[[1]]", ChangedAt = _now });
        var act = () => context.SaveChangesAsync(token);

        (await act.Should().ThrowAsync<DbUpdateException>()).WithInnerException<SqlException>().WithMessage("*CK_CardArrangements_DefaultOrder*");
    }

    [Fact]
    public async Task ADataProtectionKey_IsWrittenAndReadBack()
    {
        var token = TestContext.Current.CancellationToken;
        var name = $"key-{Guid.NewGuid():N}";

        await using (var context = database.CreateContext())
        {
            context.DataProtectionKeys.Add(new DataProtectionKey { FriendlyName = name, Xml = "<key />" });
            await context.SaveChangesAsync(token);
        }

        await using (var context = database.CreateContext())
        {
            var key = await context.DataProtectionKeys.SingleAsync(k => k.FriendlyName == name, token);

            key.Xml.Should().Be("<key />");
        }
    }

    [Fact]
    public async Task ASecondInbox_IsRefused()
    {
        var token = TestContext.Current.CancellationToken;

        await using var context = database.CreateContext();
        var user = NewUser("inbox");
        user.Projects.Add(new Project { Name = "Inbox", IsInbox = true, CreatedAt = _now });
        user.Projects.Add(new Project { Name = "Second inbox", IsInbox = true, CreatedAt = _now });
        context.Add(user);

        var act = () => context.SaveChangesAsync(token);

        (await act.Should().ThrowAsync<DbUpdateException>()).WithInnerException<SqlException>().WithMessage("*UX_Projects_OwnerId_Inbox*");
    }

    [Fact]
    public async Task DeletingAProject_RemovesItsLabelsAndMemberships_ButNotTheItem()
    {
        var token = TestContext.Current.CancellationToken;
        int itemId, projectId;

        await using (var context = database.CreateContext())
        {
            var user = NewUser("delete");
            var work = new Project { Name = "Work", CreatedAt = _now };
            var waiting = new Label { Name = "waiting", Colour = Colour.Plane };
            work.Labels.Add(waiting);
            work.Members.Add(new ProjectMember { User = NewUser("colleague"), Role = ProjectRole.Viewer, AddedAt = _now });
            user.Projects.Add(work);

            var item = new Item { Owner = user, CreatedBy = user, Title = "Fix the login bug", CreatedAt = _now, UpdatedAt = _now };
            var inWork = new ItemProject { Project = work };
            inWork.Labels.Add(new ItemProjectLabel { Label = waiting });
            item.Placements.Add(inWork);

            context.AddRange(user, item);
            await context.SaveChangesAsync(token);

            (itemId, projectId) = (item.Id, work.Id);
        }

        await using (var context = database.CreateContext())
        {
            await context.Projects.Where(p => p.Id == projectId).ExecuteDeleteAsync(token);
        }

        await using (var context = database.CreateContext())
        {
            var item = await context.Items.Include(i => i.Placements).SingleAsync(i => i.Id == itemId, token);

            item.Placements.Should().BeEmpty();
            (await context.ItemProjectLabels.AnyAsync(use => use.ItemId == itemId, token)).Should().BeFalse();
            (await context.Labels.AnyAsync(l => l.ProjectId == projectId, token)).Should().BeFalse();
            (await context.ProjectMembers.AnyAsync(m => m.ProjectId == projectId, token)).Should().BeFalse();
        }
    }

    // The keys of a place. An item is in its owner's projects alone: a place names one owner, who must be the
    // item's and the project's, so whichever of the two a wrong row names, the other key finds no match.
    [Theory]
    [InlineData(false, "FK_ItemProjects_Projects")]
    [InlineData(true, "FK_ItemProjects_Items")]
    public async Task AnItemInAnotherOwnersProject_IsRefused(bool namesTheProjectsOwner, string constraint)
    {
        var token = TestContext.Current.CancellationToken;
        int itemId, ownerId, strangerId, projectId;

        await using (var context = database.CreateContext())
        {
            var owner = NewUser($"owner-{Guid.NewGuid():N}");
            var stranger = NewUser($"stranger-{Guid.NewGuid():N}");
            var theirs = new Project { Name = "Theirs", CreatedAt = _now };
            stranger.Projects.Add(theirs);
            var item = new Item { Owner = owner, CreatedBy = owner, Title = "Renew the car insurance", CreatedAt = _now, UpdatedAt = _now };

            context.AddRange(owner, stranger, item);
            await context.SaveChangesAsync(token);

            (itemId, ownerId, strangerId, projectId) = (item.Id, owner.Id, stranger.Id, theirs.Id);
        }

        await using (var context = database.CreateContext())
        {
            context.ItemProjects.Add(new ItemProject { ItemId = itemId, ProjectId = projectId, OwnerId = namesTheProjectsOwner ? strangerId : ownerId });
            var act = () => context.SaveChangesAsync(token);

            (await act.Should().ThrowAsync<DbUpdateException>()).WithInnerException<SqlException>().WithMessage($"*{constraint}*");
        }
    }

    // A label is on an item in the label's project, and only where that project holds the item.
    [Theory]
    [InlineData(true, "FK_ItemProjectLabels_Labels")]
    [InlineData(false, "FK_ItemProjectLabels_ItemProjects")]
    public async Task ALabelOnAnItem_ThatItsProjectDoesNotHold_IsRefused(bool namesTheItemsProject, string constraint)
    {
        var token = TestContext.Current.CancellationToken;
        var placed = await PlaceWithLabelAsync(token);

        await using var context = database.CreateContext();

        // The label of the project that does not hold the item, said to be on it in the one that does, or in its own.
        context.ItemProjectLabels.Add(new ItemProjectLabel { ItemId = placed.ItemId, ProjectId = namesTheItemsProject ? placed.HomeId : placed.WorkId, LabelId = placed.WaitingId });
        var act = () => context.SaveChangesAsync(token);

        (await act.Should().ThrowAsync<DbUpdateException>()).WithInnerException<SqlException>().WithMessage($"*{constraint}*");
    }

    [Fact]
    public async Task ALabelThatIsOnAnItem_IsNotDeleted_AndIsNotOnItTwice_AndGoesWithThePlace()
    {
        var token = TestContext.Current.CancellationToken;
        var placed = await PlaceWithLabelAsync(token);

        await using var context = database.CreateContext();

        // The database takes no label away from under an item: whoever deletes one takes it off its items first.
        var delete = () => context.Labels.Where(label => label.Id == placed.UrgentId).ExecuteDeleteAsync(token);

        (await delete.Should().ThrowAsync<SqlException>()).WithMessage("*FK_ItemProjectLabels_Labels*");

        context.ItemProjectLabels.Add(new ItemProjectLabel { ItemId = placed.ItemId, ProjectId = placed.HomeId, LabelId = placed.UrgentId });
        var twice = () => context.SaveChangesAsync(token);

        (await twice.Should().ThrowAsync<DbUpdateException>()).WithInnerException<SqlException>().WithMessage("*PK_ItemProjectLabels*");

        // An item that leaves a project leaves that project's labels behind, and the label itself stays.
        await context.ItemProjects.Where(placement => placement.ItemId == placed.ItemId && placement.ProjectId == placed.HomeId).ExecuteDeleteAsync(token);

        (await context.ItemProjectLabels.AnyAsync(use => use.ItemId == placed.ItemId, token)).Should().BeFalse();
        (await context.Labels.AnyAsync(label => label.Id == placed.UrgentId, token)).Should().BeTrue();
    }

    // A user's item in the project "Home", with that project's label "urgent" on it, and a second project, "Work",
    // which does not hold the item and has the label "waiting".
    private async Task<(int ItemId, int HomeId, int WorkId, int UrgentId, int WaitingId)> PlaceWithLabelAsync(CancellationToken token)
    {
        await using var context = database.CreateContext();

        var user = NewUser($"labels-{Guid.NewGuid():N}");
        var home = new Project { Name = "Home", CreatedAt = _now };
        var work = new Project { Name = "Work", CreatedAt = _now };
        var urgent = new Label { Name = "urgent", Colour = Colour.Ivy };
        var waiting = new Label { Name = "waiting", Colour = Colour.Plane };
        home.Labels.Add(urgent);
        work.Labels.Add(waiting);
        user.Projects.AddRange([home, work]);

        var item = new Item { Owner = user, CreatedBy = user, Title = "Fix the login bug", CreatedAt = _now, UpdatedAt = _now };
        var inHome = new ItemProject { Project = home };
        inHome.Labels.Add(new ItemProjectLabel { Label = urgent });
        item.Placements.Add(inHome);

        context.AddRange(user, item);
        await context.SaveChangesAsync(token);

        return (item.Id, home.Id, work.Id, urgent.Id, waiting.Id);
    }

    private static User NewUser(string name) => new() { DisplayName = name, Email = $"{name}@example.com", CreatedAt = _now };
}