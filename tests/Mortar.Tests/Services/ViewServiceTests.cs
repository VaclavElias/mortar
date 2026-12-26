namespace Mortar.Tests.Services;

public class ViewServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Views_AreListedInTheOrderTheyWereCreated_WithTheirNamesTrimmed()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var viewService = services.GetRequiredService<ViewService>();

        var work = await viewService.CreateAsync("  Work  ", token);
        var home = await viewService.CreateAsync("Home", token);

        var views = await viewService.GetViewsAsync(token);

        views.Select(view => view.Id).Should().Equal(work.Id, home.Id);
        views[0].Name.Should().Be("Work");
        views[0].Projects.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AnEmptyName_IsRefused(string name)
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var viewService = services.GetRequiredService<ViewService>();

        var act = () => viewService.CreateAsync(name, token);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task AView_IsRenamedAndDeleted_AndItsProjectsStay()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var viewService = services.GetRequiredService<ViewService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var view = await viewService.CreateAsync("Hoem", token);
        await viewService.SetProjectAsync(view.Id, house.Id, true, token);

        await viewService.RenameAsync(view.Id, "Home", token);
        (await viewService.GetViewsAsync(token)).Should().ContainSingle().Which.Name.Should().Be("Home");

        await viewService.DeleteAsync(view.Id, token);

        (await viewService.GetViewsAsync(token)).Should().BeEmpty();
        (await projectService.GetProjectsAsync(token)).Should().ContainSingle(project => project.Id == house.Id);
    }

    [Fact]
    public async Task AProject_IsPutInAViewAndTakenOut_ButNeverTheInbox()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var viewService = services.GetRequiredService<ViewService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var view = await viewService.CreateAsync("Home", token);
        int inboxId;

        await using (var context = database.CreateContext())
        {
            inboxId = await context.Projects.Where(project => project.OwnerId == user.Id && project.IsInbox).Select(project => project.Id).SingleAsync(token);
        }

        await viewService.SetProjectAsync(view.Id, house.Id, true, token);
        await viewService.SetProjectAsync(view.Id, house.Id, true, token);
        await viewService.SetProjectAsync(view.Id, inboxId, true, token);

        (await viewService.GetViewsAsync(token)).Single().Projects.Should().ContainSingle().Which.Id.Should().Be(house.Id);

        await viewService.SetProjectAsync(view.Id, house.Id, false, token);

        (await viewService.GetViewsAsync(token)).Single().Projects.Should().BeEmpty();
    }

    [Fact]
    public async Task TheBoardOfAView_HasTheInboxAndThatViewsProjectsOnly()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var viewService = services.GetRequiredService<ViewService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var house = await projectService.CreateAsync("House", token);
        var office = await projectService.CreateAsync("Office", token);
        var home = await viewService.CreateAsync("Home", token);
        await viewService.SetProjectAsync(home.Id, house.Id, true, token);

        var board = await services.GetRequiredService<BoardQueries>().GetAsync(home.Id, token);
        var everything = await services.GetRequiredService<BoardQueries>().GetAsync(null, token);

        board.Cards.Should().HaveCount(2);
        board.Cards[0].IsInbox.Should().BeTrue();
        board.Cards[1].ProjectId.Should().Be(house.Id);
        everything.Cards.Select(card => card.ProjectId).Should().Contain([house.Id, office.Id]);
    }

    [Fact]
    public async Task AnotherUsersView_IsNeitherSeenNorChanged_AndTakesNoneOfMyProjects()
    {
        var token = TestContext.Current.CancellationToken;
        await using var ownerServices = await database.SignInNewUserAsync(token);
        await using var strangerServices = await database.SignInNewUserAsync(token);
        var ownerViews = ownerServices.GetRequiredService<ViewService>();
        var strangerViews = strangerServices.GetRequiredService<ViewService>();
        var ownerProjects = ownerServices.GetRequiredService<ProjectService>();
        var strangerProjects = strangerServices.GetRequiredService<ProjectService>();
        var view = await ownerViews.CreateAsync("Home", token);
        var house = await ownerProjects.CreateAsync("House", token);
        await ownerViews.SetProjectAsync(view.Id, house.Id, true, token);
        var theirs = await strangerProjects.CreateAsync("Theirs", token);

        await strangerViews.RenameAsync(view.Id, "Taken", token);
        await strangerViews.SetProjectAsync(view.Id, theirs.Id, true, token);
        await strangerViews.DeleteAsync(view.Id, token);
        await ownerViews.SetProjectAsync(view.Id, theirs.Id, true, token);

        (await strangerViews.GetViewsAsync(token)).Should().BeEmpty();
        (await strangerServices.GetRequiredService<BoardQueries>().GetAsync(view.Id, token)).Cards.Should().ContainSingle().Which.IsInbox.Should().BeTrue();

        var kept = (await ownerViews.GetViewsAsync(token)).Should().ContainSingle().Subject;
        kept.Name.Should().Be("Home");
        kept.Projects.Should().ContainSingle().Which.Id.Should().Be(house.Id);
    }

    [Fact]
    public async Task EveryChange_RaisesChanged()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var viewService = services.GetRequiredService<ViewService>();
        var projectService = services.GetRequiredService<ProjectService>();
        var changes = 0;
        services.GetRequiredService<ChangeNotifier>().Changed += change => changes += change.Kind == DataChange.Views ? 1 : 0;

        var view = await viewService.CreateAsync("Work", token);
        var project = await projectService.CreateAsync("Garden", token);
        await viewService.RenameAsync(view.Id, "Office", token);
        await viewService.SetProjectAsync(view.Id, project.Id, true, token);
        await viewService.DeleteAsync(view.Id, token);

        changes.Should().Be(4);
    }
}