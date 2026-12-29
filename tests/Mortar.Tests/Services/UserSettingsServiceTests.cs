namespace Mortar.Tests.Services;

public class UserSettingsServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ANewUser_HasNoColourOfTheirOwn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var settingsService = services.GetRequiredService<UserSettingsService>();

        var settings = await settingsService.GetAsync(token);

        settings.PrimaryColour.Should().BeNull();
    }

    [Fact]
    public async Task ThePrimaryColour_IsStoredByName_AndClearedAgain()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();

        await settingsService.SetPrimaryColourAsync(Colour.Sky, token);

        (await settingsService.GetAsync(token)).PrimaryColour.Should().Be(Colour.Sky);
        (await database.ScalarAsync<string>($"SELECT Settings FROM dbo.Users WHERE Id = {user.Id}")).Should().Contain("\"Sky\"");

        await settingsService.SetPrimaryColourAsync(null, token);

        (await settingsService.GetAsync(token)).PrimaryColour.Should().BeNull();
    }

    [Fact]
    public async Task TheDensity_StartsComfortable_AndIsStoredByName()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();

        (await settingsService.GetAsync(token)).Density.Should().Be(Density.Comfortable);

        await settingsService.SetDensityAsync(Density.Compact, token);

        (await settingsService.GetAsync(token)).Density.Should().Be(Density.Compact);
        (await database.ScalarAsync<string>($"SELECT Settings FROM dbo.Users WHERE Id = {user.Id}")).Should().Contain("\"Compact\"");
    }

    [Fact]
    public async Task TheSeasonAndMotion_ArePersonal_AndTheSeasonIsStoredByName()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        await using var other = await database.SignInNewUserAsync(token);
        var settingsService = services.GetRequiredService<UserSettingsService>();

        await settingsService.SetSeasonAsync(Season.FirstSnow, true, token);

        var settings = await settingsService.GetAsync(token);
        settings.Season.Should().Be(Season.FirstSnow);
        settings.ReduceMotion.Should().BeTrue();
        (await database.ScalarAsync<string>($"SELECT Settings FROM dbo.Users WHERE Id = {user.Id}")).Should().Contain("\"FirstSnow\"");

        var otherSettings = await other.GetRequiredService<UserSettingsService>().GetAsync(token);
        otherSettings.Season.Should().Be(Season.Automatic);
        otherSettings.ReduceMotion.Should().BeFalse();

        await settingsService.SetSeasonAsync(Season.None, false, token);
        (await settingsService.GetAsync(token)).Season.Should().Be(Season.None);
        await settingsService.SetSeasonAsync(Season.Automatic, false, token);

        settings = await settingsService.GetAsync(token);
        settings.Season.Should().Be(Season.Automatic);
        settings.ReduceMotion.Should().BeFalse();
    }

    [Fact]
    public async Task AUserFromBeforeTheSettings_ReadsAsTheDefaults()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();

        // The column's default for the rows that were there before the script ran.
        await database.ScalarAsync<object>($"UPDATE dbo.Users SET Settings = N'{{}}' WHERE Id = {user.Id}");

        var settings = await settingsService.GetAsync(token);
        settings.PrimaryColour.Should().BeNull();
        settings.Season.Should().Be(Season.Automatic);
        settings.ReduceMotion.Should().BeFalse();
    }

    [Fact]
    public async Task TheCardLabels_StartAsNone_AndAreStoredByName_BesideTheColour()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();

        (await settingsService.GetAsync(token)).CardLabels.Should().Be(CardLabelDisplay.None);

        await settingsService.SetPrimaryColourAsync(Colour.Sky, token);
        await settingsService.SetCardLabelsAsync(CardLabelDisplay.Dots, token);

        var settings = await settingsService.GetAsync(token);

        settings.CardLabels.Should().Be(CardLabelDisplay.Dots);
        settings.PrimaryColour.Should().Be(Colour.Sky);
        (await database.ScalarAsync<string>($"SELECT Settings FROM dbo.Users WHERE Id = {user.Id}")).Should().Contain("\"Dots\"");
    }

    [Fact]
    public async Task SettingsStoredBeforeASettingExisted_ReadItAsItsDefault()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;

        await database.ScalarAsync<int>($"UPDATE dbo.Users SET Settings = N'{{\"PrimaryColour\":\"Park\"}}' WHERE Id = {user.Id}; SELECT 1");

        var settingsService = services.GetRequiredService<UserSettingsService>();
        var settings = await settingsService.GetAsync(token);

        settings.PrimaryColour.Should().Be(Colour.Park);
        settings.CardLabels.Should().Be(CardLabelDisplay.None);
        settings.CardLayout.Should().Be(CardLayout.Standard);
        settings.CardsViewId.Should().BeNull();
        settings.Season.Should().Be(Season.Automatic);
        settings.ReduceMotion.Should().BeFalse();

        await settingsService.SetSeasonAsync(Season.Summer, false, token);

        settings = await settingsService.GetAsync(token);
        settings.PrimaryColour.Should().Be(Colour.Park);
        settings.Season.Should().Be(Season.Summer);
    }

    [Fact]
    public async Task TheCardLayout_StartsAsStandard_AndIsStoredByName()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();

        (await settingsService.GetAsync(token)).CardLayout.Should().Be(CardLayout.Standard);

        await settingsService.SetCardLayoutAsync(CardLayout.Narrow, token);

        (await settingsService.GetAsync(token)).CardLayout.Should().Be(CardLayout.Narrow);
        (await database.ScalarAsync<string>($"SELECT Settings FROM dbo.Users WHERE Id = {user.Id}")).Should().Contain("\"Narrow\"");
    }

    [Fact]
    public async Task AView_KeepsALayoutOfItsOwn_AndOneWithNoneFollowsThatOfEveryProject()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();
        var viewService = services.GetRequiredService<ViewService>();
        var work = await viewService.CreateAsync("Work", token);
        var hobbies = await viewService.CreateAsync("Hobbies", token);

        await settingsService.SetCardLayoutAsync(CardLayout.Narrow, token);
        await settingsService.SetViewCardLayoutAsync(work.Id, CardLayout.Wide, token);

        var settings = await settingsService.GetAsync(token);
        settings.CardLayoutOf(null).Should().Be(CardLayout.Narrow);
        settings.CardLayoutOf(work.Id).Should().Be(CardLayout.Wide);
        settings.CardLayoutOf(hobbies.Id).Should().Be(CardLayout.Narrow, "a view with no layout of its own follows that of every project");

        await settingsService.SetViewCardLayoutAsync(work.Id, CardLayout.Gradual, token);
        await settingsService.SetCardLayoutAsync(CardLayout.Standard, token);

        settings = await settingsService.GetAsync(token);
        settings.ViewCardLayouts.Should().ContainSingle("a view is there once");
        settings.CardLayoutOf(work.Id).Should().Be(CardLayout.Gradual);
        settings.CardLayoutOf(hobbies.Id).Should().Be(CardLayout.Standard);
        (await database.ScalarAsync<string>($"SELECT Settings FROM dbo.Users WHERE Id = {user.Id}")).Should().Contain("\"Gradual\"", "a layout is stored by its name");
    }

    [Fact]
    public async Task ALayout_IsNotKeptForAViewOfSomebodyElse_AndThatOfADeletedViewIsDropped()
    {
        var token = TestContext.Current.CancellationToken;
        await using var otherServices = await database.SignInNewUserAsync(token);
        var theirView = await otherServices.GetRequiredService<ViewService>().CreateAsync("Theirs", token);
        await using var services = await database.SignInNewUserAsync(token);
        var settingsService = services.GetRequiredService<UserSettingsService>();
        var viewService = services.GetRequiredService<ViewService>();
        var work = await viewService.CreateAsync("Work", token);
        var hobbies = await viewService.CreateAsync("Hobbies", token);

        await settingsService.SetViewCardLayoutAsync(theirView.Id, CardLayout.Wide, token);
        await settingsService.SetViewCardLayoutAsync(theirView.Id + 1000, CardLayout.Wide, token);

        (await settingsService.GetAsync(token)).ViewCardLayouts.Should().BeNullOrEmpty();

        await settingsService.SetViewCardLayoutAsync(work.Id, CardLayout.Wide, token);
        await viewService.DeleteAsync(work.Id, token);
        await settingsService.SetViewCardLayoutAsync(hobbies.Id, CardLayout.Narrow, token);

        (await settingsService.GetAsync(token)).ViewCardLayouts.Should().ContainSingle().Which.ViewId.Should().Be(hobbies.Id);
    }

    [Fact]
    public async Task TheCardsView_IsRemembered_AndForgottenAgain()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        var settingsService = services.GetRequiredService<UserSettingsService>();
        var view = await services.GetRequiredService<ViewService>().CreateAsync("Home", token);

        (await settingsService.GetAsync(token)).CardsViewId.Should().BeNull();

        await settingsService.SetCardsViewAsync(view.Id, token);

        (await settingsService.GetAsync(token)).CardsViewId.Should().Be(view.Id);

        await settingsService.SetCardsViewAsync(null, token);

        (await settingsService.GetAsync(token)).CardsViewId.Should().BeNull();
    }

    [Fact]
    public async Task AViewOfSomebodyElse_IsNotRemembered()
    {
        var token = TestContext.Current.CancellationToken;
        await using var otherServices = await database.SignInNewUserAsync(token);
        var theirView = await otherServices.GetRequiredService<ViewService>().CreateAsync("Theirs", token);
        await using var services = await database.SignInNewUserAsync(token);
        var settingsService = services.GetRequiredService<UserSettingsService>();

        await settingsService.SetCardsViewAsync(theirView.Id, token);
        await settingsService.SetCardsViewAsync(theirView.Id + 1000, token);

        (await settingsService.GetAsync(token)).CardsViewId.Should().BeNull();
    }
}