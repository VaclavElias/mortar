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

        version.Should().Be(9);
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

            var item = new Item { Owner = user, CreatedBy = friend, Title = "Renew the car insurance", Body = "Before **March**.", CreatedAt = _now, UpdatedAt = _now };
            item.Projects.AddRange([inbox, home]);
            item.Stars.Add(new ItemStar { User = friend });
            item.Labels.Add(urgent);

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
                .Include(i => i.Projects).ThenInclude(p => p.Members).ThenInclude(m => m.User)
                .Include(i => i.Projects).ThenInclude(p => p.Labels)
                .Include(i => i.Projects).ThenInclude(p => p.Views)
                .Include(i => i.Labels)
                .Include(i => i.Stars).ThenInclude(s => s.User)
                .AsSplitQuery()
                .SingleAsync(i => i.Id == itemId, token);

            item.Title.Should().Be("Renew the car insurance");
            item.Body.Should().Be("Before **March**.");
            item.IsStarred.Should().BeTrue();
            item.Stars.Should().ContainSingle().Which.User!.Email.Should().Be("friend@example.com");
            item.IsDone.Should().BeFalse();
            item.IsArchived.Should().BeFalse();
            item.CreatedAt.Should().Be(_now);
            item.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
            item.Owner!.Email.Should().Be("mapping@example.com");
            item.Owner.Logins.Should().ContainSingle(l => l.Provider == "google");
            item.Projects.Select(p => p.Name).Should().BeEquivalentTo("Inbox", "Home");
            item.Projects.Single(p => p.Name == "Home").Labels.Should().ContainSingle(l => l.Name == "urgent");
            item.Labels.Should().ContainSingle(l => l.Colour == Colour.Ivy);
            item.Owner.Settings.PrimaryColour.Should().Be(Colour.Sky);
            item.Projects.Single(p => p.Name == "Home").Colour.Should().Be(Colour.Park);
            item.Projects.Single(p => p.Name == "Home").Views.Should().ContainSingle(v => v.Name == "Personal");
            item.Projects.Single(p => p.Name == "Inbox").Colour.Should().BeNull();
            item.CreatedBy!.Email.Should().Be("friend@example.com");
            item.Projects.Single(p => p.Name == "Inbox").Members.Should().BeEmpty();

            var member = item.Projects.Single(p => p.Name == "Home").Members.Should().ContainSingle().Subject;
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
            item.IsDone = true;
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
            item.Projects.Add(work);
            item.Labels.Add(waiting);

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
            var item = await context.Items.Include(i => i.Projects).Include(i => i.Labels).SingleAsync(i => i.Id == itemId, token);

            item.Projects.Should().BeEmpty();
            item.Labels.Should().BeEmpty();
            (await context.Labels.AnyAsync(l => l.ProjectId == projectId, token)).Should().BeFalse();
            (await context.ProjectMembers.AnyAsync(m => m.ProjectId == projectId, token)).Should().BeFalse();
        }
    }

    private static User NewUser(string name) => new() { DisplayName = name, Email = $"{name}@example.com", CreatedAt = _now };
}