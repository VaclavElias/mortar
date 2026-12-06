namespace Mortar.Tests.Services;

public class UserSettingsServiceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task ANewUser_HasNoColourOfTheirOwn()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, _) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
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
    public async Task AUserFromBeforeTheSettings_ReadsAsTheDefaults()
    {
        var token = TestContext.Current.CancellationToken;
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        await using var disposal = services;
        var settingsService = services.GetRequiredService<UserSettingsService>();

        // The column's default for the rows that were there before the script ran.
        await database.ScalarAsync<object>($"UPDATE dbo.Users SET Settings = N'{{}}' WHERE Id = {user.Id}");

        (await settingsService.GetAsync(token)).PrimaryColour.Should().BeNull();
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

        var settings = await services.GetRequiredService<UserSettingsService>().GetAsync(token);

        settings.PrimaryColour.Should().Be(Colour.Park);
        settings.CardLabels.Should().Be(CardLabelDisplay.None);
    }
}