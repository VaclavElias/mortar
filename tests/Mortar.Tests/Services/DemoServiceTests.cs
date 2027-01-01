namespace Mortar.Tests.Services;

/// <summary>
/// The demo is one user for the whole database, so these tests share it, in whatever order they run. A test
/// that depends on the demo's age starts by making the one it finds out of date.
/// </summary>
public class DemoServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private const string DemoProvider = "demo";

    private static readonly DateTimeOffset _start = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task TheDemo_IsOneBusyUser_WhoseRowsAreAllTheirOwn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = CreateServices(new Clock(_start));
        var demoService = services.GetRequiredService<DemoService>();

        await demoService.EnsureAsync(token);

        var user = await demoService.GetUserAsync(token);
        user.Should().NotBeNull();
        user.DisplayName.Should().Be("Demo visitor");

        await using var context = database.CreateContext();

        var projects = await context.Projects.AsNoTracking().Include(project => project.Labels).Where(project => project.OwnerId == user.Id).ToListAsync(token);
        var items = await context.Items.AsNoTracking().Include(item => item.Placements).ThenInclude(placement => placement.Labels).Include(item => item.Stars).AsSplitQuery().Where(item => item.OwnerId == user.Id).ToListAsync(token);
        var inboxId = projects.Single(project => project.IsInbox).Id;
        var views = await context.Views.AsNoTracking().Include(view => view.Projects).Where(view => view.OwnerId == user.Id).ToListAsync(token);

        projects.Select(project => project.Name).Should().BeEquivalentTo(
            "Inbox", "Household", "Shopping", "Home DIY", "The cabin", "Website relaunch", "Lisbon with friends", "Reading");
        projects.Should().ContainSingle(project => project.IsInbox);
        projects.Where(project => !project.IsInbox).Should().OnlyContain(project => project.Colour != null);
        projects.Should().OnlyContain(project => project.Labels.Count >= 4);

        views.Select(view => view.Name).Should().BeEquivalentTo("Home", "Work", "This week");
        views.Should().OnlyContain(view => view.Projects.Count > 0 && view.Projects.All(project => project.OwnerId == user.Id && !project.IsInbox));

        items.Should().HaveCountGreaterThanOrEqualTo(80);
        items.Where(item => item.ParentId != null).Should().NotBeEmpty().And.OnlyContain(subtask => subtask.Placements.Count == 0, "a subtask is where its item is");
        items.Where(item => item.ParentId == null).Should().OnlyContain(item => item.Placements.Count > 0 && item.Placements.All(placement => placement.OwnerId == user.Id && projects.Exists(project => project.Id == placement.ProjectId)));
        items.Should().OnlyContain(item => item.Placements.Count <= 1 || item.Placements.All(placement => placement.ProjectId != inboxId), "an item in another project is not in the inbox");
        items.SelectMany(item => item.Placements).SelectMany(placement => placement.Labels)
            .Should().OnlyContain(use => projects.Single(project => project.Id == use.ProjectId).Labels.Exists(label => label.Id == use.LabelId), "a label goes only on an item of its project");
        items.Should().OnlyContain(item => item.CreatedAt <= user.CreatedAt && item.CreatedAt > user.CreatedAt.AddDays(-31));

        // The demo shows every state an item can be in.
        items.Should().Contain(item => item.DoneAt != null);
        items.Should().Contain(item => item.Stars.Count > 0);
        items.SelectMany(item => item.Stars).Should().OnlyContain(star => star.UserId == user.Id);
        items.Should().Contain(item => item.ArchivedAt != null);
        items.Should().Contain(item => item.Placements.Count > 1);
        items.Should().Contain(item => item.Placements.Sum(placement => placement.Labels.Count) > 1);
        items.Should().Contain(item => item.Body.Contains('|'));
        items.Should().Contain(item => item.Placements.Any(placement => placement.ProjectId == inboxId));

        // What is done or archived says when: after it was added, before the demo was built, and an archived item
        // was last changed as it was put away.
        items.Where(item => item.DoneAt != null).Should().OnlyContain(item => item.DoneAt >= item.CreatedAt && item.DoneAt <= user.CreatedAt);
        items.Where(item => item.ArchivedAt != null).Should().OnlyContain(item => item.ArchivedAt >= item.CreatedAt && item.ArchivedAt <= user.CreatedAt && item.UpdatedAt == item.ArchivedAt);
    }

    [Fact]
    public async Task TheDemosCards_AreDealtInTheOrderOfItsContent_WithNothingArranged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = CreateServices(new Clock(_start));
        var demoService = services.GetRequiredService<DemoService>();
        await demoService.EnsureAsync(token);
        var user = await demoService.GetUserAsync(token);
        await using var visitor = database.CreateServicesFor(user!, isReadOnly: true);

        var board = await visitor.GetRequiredService<BoardQueries>().GetAsync(null, token);

        board.HasArrangements.Should().BeFalse();
        board.Cards.Select(card => card.Name).Should().Equal("Inbox", "Household", "Shopping", "Home DIY", "The cabin", "Website relaunch", "Lisbon with friends", "Reading");
        (await CountAsync($"SELECT COUNT(*) FROM dbo.CardArrangements WHERE UserId = {user!.Id}")).Should().Be(0);
    }

    [Fact]
    public async Task ASecondStart_BuildsNothing()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = CreateServices(new Clock(_start));
        var demoService = services.GetRequiredService<DemoService>();
        await demoService.EnsureAsync(token);
        var first = await demoService.GetUserAsync(token);

        var wasBuilt = await demoService.EnsureAsync(token);

        wasBuilt.Should().BeFalse();
        (await demoService.GetUserAsync(token))!.Id.Should().Be(first!.Id);
        (await CountAsync("SELECT COUNT(*) FROM dbo.UserLogins WHERE Provider = 'demo'")).Should().Be(1);
    }

    [Fact]
    public async Task ADemoOfAnotherVersion_IsReplaced_WithAllItsRows()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = CreateServices(new Clock(_start));
        var demoService = services.GetRequiredService<DemoService>();
        await demoService.EnsureAsync(token);
        var old = await demoService.GetUserAsync(token);

        await MakeTheDemoOutOfDateAsync(token);

        (await demoService.GetUserAsync(token)).Should().BeNull("the demo of another version is not the one to sign in to");

        var wasBuilt = await demoService.EnsureAsync(token);

        wasBuilt.Should().BeTrue();
        var current = await demoService.GetUserAsync(token);
        current!.Id.Should().NotBe(old!.Id);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Users WHERE Id = {old.Id}")).Should().Be(0);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Projects WHERE OwnerId = {old.Id}")).Should().Be(0);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Items WHERE OwnerId = {old.Id}")).Should().Be(0);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Views WHERE OwnerId = {old.Id}")).Should().Be(0);
        (await CountAsync("SELECT COUNT(*) FROM dbo.UserLogins WHERE Provider = 'demo'")).Should().Be(1);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Items WHERE OwnerId = {current.Id}")).Should().BeGreaterThanOrEqualTo(80);
    }

    [Fact]
    public async Task ADemoThatIsTooOld_IsBuiltAgain_AndAYoungerOneIsKept()
    {
        var token = TestContext.Current.CancellationToken;
        var clock = new Clock(_start);
        await using var services = CreateServices(clock);
        var demoService = services.GetRequiredService<DemoService>();

        await MakeTheDemoOutOfDateAsync(token);

        (await demoService.EnsureAsync(token)).Should().BeTrue();
        var built = await demoService.GetUserAsync(token);

        clock.Now = _start.AddDays(29);
        (await demoService.EnsureAsync(token)).Should().BeFalse();

        clock.Now = _start.AddDays(31);
        (await demoService.EnsureAsync(token)).Should().BeTrue();

        var rebuilt = await demoService.GetUserAsync(token);
        rebuilt!.Id.Should().NotBe(built!.Id);
        rebuilt.CreatedAt.Should().Be(clock.Now.UtcDateTime);
    }

    [Fact]
    public async Task ARebuild_LeavesARealUserAlone()
    {
        var token = TestContext.Current.CancellationToken;
        var (userServices, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = userServices;
        var project = await userServices.GetRequiredService<ProjectService>().CreateAsync("Garden", token);
        await userServices.GetRequiredService<ItemService>().CaptureAsync("Plant bulbs", project.Id, token);
        await userServices.GetRequiredService<ViewService>().CreateAsync("Outside", token);

        var clock = new Clock(_start);
        await using var services = CreateServices(clock);
        var demoService = services.GetRequiredService<DemoService>();
        await MakeTheDemoOutOfDateAsync(token);
        await demoService.EnsureAsync(token);
        clock.Now = clock.Now.AddDays(40);

        (await demoService.EnsureAsync(token)).Should().BeTrue();

        (await CountAsync($"SELECT COUNT(*) FROM dbo.Users WHERE Id = {user.Id}")).Should().Be(1);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Projects WHERE OwnerId = {user.Id}")).Should().Be(2);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Items WHERE OwnerId = {user.Id}")).Should().Be(1);
        (await CountAsync($"SELECT COUNT(*) FROM dbo.Views WHERE OwnerId = {user.Id}")).Should().Be(1);
    }

    private ServiceProvider CreateServices(Clock clock) =>
        new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(clock).AddMortarServices(database.ConnectionString).BuildServiceProvider();

    private async Task<int> CountAsync(string sql) => await database.ScalarAsync<int>(sql);

    // A demo whose login has another key is of another version of the content, which the next start replaces.
    private async Task MakeTheDemoOutOfDateAsync(CancellationToken token)
    {
        await using var context = database.CreateContext();

        await context.Database.ExecuteSqlAsync($"UPDATE dbo.UserLogins SET ProviderKey = 'an older version' WHERE Provider = {DemoProvider}", token);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}