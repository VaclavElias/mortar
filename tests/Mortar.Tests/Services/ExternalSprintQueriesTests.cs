using Microsoft.Extensions.Options;
using Mortar.Infrastructure;
using Mortar.Infrastructure.AzureDevOps;

namespace Mortar.Tests.Services;

/// <summary>
/// The sprints of a linked project: the user they are read for gets them on that project, and nobody else and no
/// other project does, though all share one memory. The source is the test's own.
/// </summary>
public class ExternalSprintQueriesTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private readonly ExternalSprintStore _store = new();
    private readonly FakeSource _source = new();

    [Fact]
    public async Task TheLinkedUser_ReadsTheSprints_AndFindsThemThereAfterwards()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposing = services;
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Work", token);
        var queries = Queries(services, user.Id, project.Id);

        (await queries.GetSprintsAsync(project.Id, token)).Should().Be(ExternalLoad.NotLoaded);

        var load = await queries.GetSprintsAfreshAsync(project.Id, token);

        load!.Sprints.Single().Items.Single().Title.Should().Be("Paint the shed");
        load.LoadedAt.Should().NotBeNull();
        load.Error.Should().BeNull();
        _source.Asked.Should().Equal("Sprint 1");
        (await queries.GetSprintsAsync(project.Id, token)).Should().BeSameAs(load);
        queries.GetIsLinked(project.Id).Should().BeTrue();
    }

    [Fact]
    public async Task AnotherUser_AndAnotherProject_GetNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposing = services;
        var projects = services.GetRequiredService<ProjectService>();
        var linked = await projects.CreateAsync("Work", token);
        var other = await projects.CreateAsync("Home", token);
        await Queries(services, user.Id, linked.Id).GetSprintsAfreshAsync(linked.Id, token);

        var (strangerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposingStranger = strangerServices;
        var stranger = Queries(strangerServices, user.Id, linked.Id);

        stranger.GetIsLinked(linked.Id).Should().BeFalse();
        (await stranger.GetSprintsAsync(linked.Id, token)).Should().BeNull();
        (await stranger.GetSprintsAfreshAsync(linked.Id, token)).Should().BeNull();
        (await Queries(services, user.Id, linked.Id).GetSprintsAsync(other.Id, token)).Should().BeNull();
        _source.Asked.Should().HaveCount(1);
    }

    [Fact]
    public async Task AProjectThatIsNotTheUsersOwn_GetsNothing_ThoughTheSettingsNameIt()
    {
        var token = TestContext.Current.CancellationToken;
        var (ownerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposingOwner = ownerServices;
        var shared = await ownerServices.GetRequiredService<ProjectService>().CreateAsync("Shared", token);
        var (memberServices, member) = await database.CreateServicesForNewUserAsync(token);
        await using var disposingMember = memberServices;
        await database.AddMemberAsync(shared.Id, member.Id, ProjectRole.Editor, token);

        var load = await Queries(memberServices, member.Id, shared.Id).GetSprintsAfreshAsync(shared.Id, token);

        load.Should().BeNull();
        _source.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task AReadingThatFails_KeepsTheSprintsFromBefore_AndSaysWhy()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposing = services;
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Work", token);
        var queries = Queries(services, user.Id, project.Id);
        var before = await queries.GetSprintsAfreshAsync(project.Id, token);

        _source.Failure = new ExternalSourceException("Azure DevOps did not accept the token.");
        var failed = await queries.GetSprintsAfreshAsync(project.Id, token);

        failed!.Error.Should().Be("Azure DevOps did not accept the token.");
        failed.Sprints.Should().BeSameAs(before!.Sprints);
        failed.LoadedAt.Should().Be(before.LoadedAt);

        _source.Failure = null;
        (await queries.GetSprintsAfreshAsync(project.Id, token))!.Error.Should().BeNull();
    }

    [Fact]
    public async Task SettingsThatLackSomething_LinkNothing()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposing = services;
        var project = await services.GetRequiredService<ProjectService>().CreateAsync("Work", token);

        var queries = Queries(services, user.Id, project.Id, token: "");

        queries.GetIsLinked(project.Id).Should().BeFalse();
        (await queries.GetSprintsAfreshAsync(project.Id, token)).Should().BeNull();
    }

    // The queries as the app builds them, with the test's source and the settings of a link.
    private ExternalSprintQueries Queries(ServiceProvider services, int userId, int projectId, string token = "made-up-token")
    {
        AzureDevOpsOptions options = new() { Organisation = "fabrikam", Project = "Garden Shed", Token = token, MortarProjectId = projectId, UserId = userId };
        options.Sprints.Add("Sprint 1");

        return new(services.GetRequiredService<CurrentUser>(), services.GetRequiredService<IDbContextFactory<MortarDbContext>>(), _source, Options.Create(options), _store, TimeProvider.System);
    }

    private sealed class FakeSource : IExternalSource
    {
        internal List<string> Asked { get; } = [];

        internal ExternalSourceException? Failure { get; set; }

        public Task<IReadOnlyList<ExternalSprint>> GetSprintsAsync(IReadOnlyList<string> sprints, CancellationToken token)
        {
            if (Failure is not null) throw Failure;

            Asked.AddRange(sprints);

            ExternalItem item = new() { Id = 10, Title = "Paint the shed", State = "Active", Address = "https://example.com/10" };

            return Task.FromResult<IReadOnlyList<ExternalSprint>>([.. sprints.Select(sprint => new ExternalSprint(sprint, [item]))]);
        }
    }
}