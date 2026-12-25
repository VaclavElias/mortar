using System.Security.Claims;

namespace Mortar.Tests.Services;

/// <summary>
/// The services work for whoever their scope was told of, once, at its edge: a circuit, a request or a job.
/// With nobody told they refuse, and one scope works for one user.
/// </summary>
public class CurrentUserTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task WithNobodySetAsTheCaller_TheServicesRefuseToWork()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = database.CreateServices();

        var read = () => services.GetRequiredService<ItemQueries>().GetInboxAsync(token);
        var readProjects = () => services.GetRequiredService<ProjectService>().GetProjectsAsync(token);
        var readBoard = () => services.GetRequiredService<BoardQueries>().GetAsync(token: token);
        var change = () => services.GetRequiredService<ItemService>().SetStarredAsync(1, true, token);
        var create = () => services.GetRequiredService<ItemService>().CaptureAsync("Nobody's", token);
        var export = () => services.GetRequiredService<ItemTransferService>().GetCsvAsync(token);

        await read.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
        await readProjects.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
        await readBoard.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
        await change.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
        await create.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
        await export.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
    }

    [Fact]
    public async Task AVisitorWhoIsNotSignedIn_IsNobody()
    {
        await using var services = database.CreateServices();
        var currentUser = services.GetRequiredService<CurrentUser>();

        currentUser.Set(new ClaimsPrincipal(new ClaimsIdentity()));

        var ask = () => currentUser.GetId();

        ask.Should().Throw<InvalidOperationException>().WithMessage("Nobody is signed in*");
        currentUser.IsReadOnly.Should().BeFalse();
    }

    // One provider, as the app has, and a scope for each caller, as a circuit or a request is.
    [Fact]
    public async Task TwoCallers_OneAfterTheOther_EachWorkWithTheirOwn()
    {
        var token = TestContext.Current.CancellationToken;
        var (annServices, ann) = await database.CreateServicesForNewUserAsync(token);
        var (benServices, ben) = await database.CreateServicesForNewUserAsync(token);
        await annServices.DisposeAsync();
        await benServices.DisposeAsync();
        await using var services = database.CreateServices();

        await using (var first = services.CreateAsyncScope())
        {
            first.ServiceProvider.GetRequiredService<CurrentUser>().Set(MortarPrincipal.Create(ann));

            await first.ServiceProvider.GetRequiredService<ItemService>().CaptureAsync("Ann's", token);
        }

        await using var second = services.CreateAsyncScope();
        second.ServiceProvider.GetRequiredService<CurrentUser>().Set(MortarPrincipal.Create(ben, isReadOnly: true));

        // The second caller finds nothing of the first, and is read only though the first was not.
        (await second.ServiceProvider.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().BeEmpty();
        (await second.ServiceProvider.GetRequiredService<ItemService>().SetStarredAsync(1, true, token)).Should().Be(ChangeOutcome.ReadOnly);

        await using var third = services.CreateAsyncScope();
        third.ServiceProvider.GetRequiredService<CurrentUser>().Set(MortarPrincipal.Create(ann));

        (await third.ServiceProvider.GetRequiredService<ItemQueries>().GetInboxAsync(token)).Should().ContainSingle().Which.Title.Should().Be("Ann's");

        // A scope that nobody told of a caller stays nobody's, whoever the others work for.
        await using var untold = services.CreateAsyncScope();
        var read = () => untold.ServiceProvider.GetRequiredService<ItemQueries>().GetInboxAsync(token);

        await read.Should().ThrowAsync<InvalidOperationException>().WithMessage("Nobody is signed in*");
    }

    [Fact]
    public async Task ASecondCallerInOneScope_IsRefused()
    {
        var token = TestContext.Current.CancellationToken;
        var (annServices, ann) = await database.CreateServicesForNewUserAsync(token);
        var (benServices, ben) = await database.CreateServicesForNewUserAsync(token);
        await using var annDisposal = annServices;
        await using var benDisposal = benServices;
        var currentUser = annServices.GetRequiredService<CurrentUser>();

        var another = () => currentUser.Set(MortarPrincipal.Create(ben));
        var sameReadOnly = () => currentUser.Set(MortarPrincipal.Create(ann, isReadOnly: true));
        var same = () => currentUser.Set(MortarPrincipal.Create(ann));
        var nobody = () => currentUser.Set(new ClaimsPrincipal(new ClaimsIdentity()));

        another.Should().Throw<InvalidOperationException>().WithMessage("*another user*");
        sameReadOnly.Should().Throw<InvalidOperationException>().WithMessage("*another user*");
        same.Should().NotThrow();
        nobody.Should().NotThrow();
        currentUser.GetId().Should().Be(ann.Id);
        currentUser.IsReadOnly.Should().BeFalse();
    }
}