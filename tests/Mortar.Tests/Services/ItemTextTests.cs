namespace Mortar.Tests.Services;

/// <summary>
/// Saving an item's title and notes: only what was edited is stored, nothing that was changed elsewhere is
/// overwritten, and a change that comes between a save's read and its write is not lost. Two sets of services
/// for one user stand for two browser tabs.
/// </summary>
public class ItemTextTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private const string Title = "Buy white paint";

    [Fact]
    public async Task ATitleChangedInOnePlace_AndNotesChangedInAnother_BothStay()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);

        var title = await tabs.First.SaveTextAsync(new ItemTextEdit(tabs.ItemId, new TextEdit(Title, "Buy the white paint"), new TextEdit("", "")), token);
        var notes = await tabs.Second.SaveTextAsync(new ItemTextEdit(tabs.ItemId, new TextEdit(Title, Title), new TextEdit("", "Two tins.")), token);

        title.Should().Be(new ItemTextResult(ChangeOutcome.Saved, "Buy the white paint", ""));
        notes.Should().Be(new ItemTextResult(ChangeOutcome.Saved, "Buy the white paint", "Two tins."), "the title was not edited here, so the old one was not put back");
        (await ReadAsync(tabs.ItemId, token)).Should().Match<Item>(item => item.Title == "Buy the white paint" && item.Body == "Two tins.");
    }

    [Fact]
    public async Task NotesChangedElsewhere_AreNotOverwritten_UntilTheUserHasSeenThem()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        await tabs.First.SaveTextAsync(NotesEdit(tabs.ItemId, "", "Theirs"), token);

        var conflict = await tabs.Second.SaveTextAsync(NotesEdit(tabs.ItemId, "", "Mine"), token);

        conflict.Should().Be(new ItemTextResult(ChangeOutcome.Conflict, Title, "Theirs"));
        (await ReadAsync(tabs.ItemId, token)).Body.Should().Be("Theirs");

        // "Replace with mine" replaces the text that was shown. A third text came meanwhile, and is shown first.
        await tabs.First.SaveTextAsync(NotesEdit(tabs.ItemId, "Theirs", "Theirs, once more"), token);

        var second = await tabs.Second.SaveTextAsync(NotesEdit(tabs.ItemId, "Theirs", "Mine"), token);

        second.Should().Be(new ItemTextResult(ChangeOutcome.Conflict, Title, "Theirs, once more"));
        (await ReadAsync(tabs.ItemId, token)).Body.Should().Be("Theirs, once more");

        var replaced = await tabs.Second.SaveTextAsync(NotesEdit(tabs.ItemId, "Theirs, once more", "Mine"), token);

        replaced.Should().Be(new ItemTextResult(ChangeOutcome.Saved, Title, "Mine"));
        (await ReadAsync(tabs.ItemId, token)).Body.Should().Be("Mine");
    }

    [Fact]
    public async Task ATextThatIsStoredAlready_IsNotWrittenAgain()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        await tabs.First.SaveTextAsync(NotesEdit(tabs.ItemId, "", "Two tins."), token);
        var before = await ReadAsync(tabs.ItemId, token);
        var announced = 0;
        tabs.SecondServices.GetRequiredService<ChangeNotifier>().Changed += _ => announced++;

        var result = await tabs.Second.SaveTextAsync(NotesEdit(tabs.ItemId, "", "Two tins."), token);

        result.Should().Be(new ItemTextResult(ChangeOutcome.Unchanged, Title, "Two tins."));
        announced.Should().Be(0);
        (await ReadAsync(tabs.ItemId, token)).Version.Should().Equal(before.Version);
    }

    [Fact]
    public async Task OneTextInConflict_DoesNotHoldTheOtherBack()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        await tabs.First.SaveTextAsync(new ItemTextEdit(tabs.ItemId, new TextEdit(Title, "Theirs"), new TextEdit("", "")), token);

        var result = await tabs.Second.SaveTextAsync(new ItemTextEdit(tabs.ItemId, new TextEdit(Title, "Mine"), new TextEdit("", "Two tins.")), token);

        result.Should().Be(new ItemTextResult(ChangeOutcome.Conflict, "Theirs", "Two tins."));
        (await ReadAsync(tabs.ItemId, token)).Should().Match<Item>(item => item.Title == "Theirs" && item.Body == "Two tins.");
    }

    // The database's collation holds these texts equal, so a comparison made by the database would let the save through.
    [Fact]
    public async Task ACapitalAndASpaceAtTheEnd_AreAChangeSomebodyElseMade()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        await tabs.First.SaveTextAsync(NotesEdit(tabs.ItemId, "", "two tins"), token);
        await tabs.First.SaveTextAsync(NotesEdit(tabs.ItemId, "two tins", "Two TINS  "), token);

        var result = await tabs.Second.SaveTextAsync(NotesEdit(tabs.ItemId, "two tins", "Mine"), token);

        result.Should().Be(new ItemTextResult(ChangeOutcome.Conflict, Title, "Two TINS  "));
    }

    [Fact]
    public async Task ATick_BetweenASavesReadAndItsWrite_IsKept_AndSoIsTheText()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        var tick = new BeforeCommand(BeforeCommand.IsItemUpdate, () => tabs.First.SetDoneAsync(tabs.ItemId, true, token));
        await using var saving = database.CreateServicesFor(tabs.User, tick);

        var result = await saving.GetRequiredService<ItemService>().SaveTextAsync(NotesEdit(tabs.ItemId, "", "Two tins."), token);

        result.Should().Be(new ItemTextResult(ChangeOutcome.Saved, Title, "Two tins."));
        tick.Matches.Should().Be(2, "the first write found the row changed and was refused, and the second went through");
        (await ReadAsync(tabs.ItemId, token)).Should().Match<Item>(item => item.DoneAt != null && item.Body == "Two tins.");
    }

    [Fact]
    public async Task ASave_JustBeforeATicksWrite_IsKept_AndSoIsTheTick()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        var save = new BeforeCommand(BeforeCommand.IsItemUpdate, () => tabs.First.SaveTextAsync(NotesEdit(tabs.ItemId, "", "Two tins."), token));
        await using var ticking = database.CreateServicesFor(tabs.User, save);

        await ticking.GetRequiredService<ItemService>().SetDoneAsync(tabs.ItemId, true, token);

        save.Matches.Should().Be(1);
        (await ReadAsync(tabs.ItemId, token)).Should().Match<Item>(item => item.DoneAt != null && item.Body == "Two tins.");
    }

    [Fact]
    public async Task AccessTakenAway_BetweenTheReadAndTheWrite_StoresNothing_AndSaysNothingOfTheItem()
    {
        var token = TestContext.Current.CancellationToken;
        var (ownerServices, _) = await database.CreateServicesForNewUserAsync(token);
        await using var ownerDisposal = ownerServices;
        var (memberServices, member) = await database.CreateServicesForNewUserAsync(token);
        await using var memberDisposal = memberServices;
        var shared = await ownerServices.GetRequiredService<ProjectService>().CreateAsync("Shopping", token);
        await database.AddMemberAsync(shared.Id, member.Id, ProjectRole.Editor, token);
        var item = await ownerServices.GetRequiredService<ItemService>().CaptureAsync(Title, shared.Id, token);
        var removal = new BeforeCommand(BeforeCommand.IsItemUpdate, () => ownerServices.GetRequiredService<SharingService>().RemoveAsync(shared.Id, member.Id, token));
        await using var saving = database.CreateServicesFor(member, removal);

        var result = await saving.GetRequiredService<ItemService>().SaveTextAsync(NotesEdit(item.Id, "", "Mine"), token);

        result.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));
        removal.Matches.Should().Be(1, "the save had read the item as the member's to change before the member was taken out");
        (await ReadAsync(item.Id, token)).Body.Should().BeEmpty();
    }

    [Fact]
    public async Task AnItemThatChangesUnderEveryWrite_IsLeftAsItIs_AndTheEditStands()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        var isDone = false;
        var ticks = new BeforeCommand(BeforeCommand.IsItemUpdate, () => tabs.First.SetDoneAsync(tabs.ItemId, isDone = !isDone, token), times: int.MaxValue);
        await using var saving = database.CreateServicesFor(tabs.User, ticks);

        var result = await saving.GetRequiredService<ItemService>().SaveTextAsync(NotesEdit(tabs.ItemId, "", "Two tins."), token);

        result.Should().Be(new ItemTextResult(ChangeOutcome.Unchanged, Title, ""), "the stored text is still the one the edit began from, so the edit can be sent again");
        ticks.Matches.Should().Be(3);
        (await ReadAsync(tabs.ItemId, token)).Body.Should().BeEmpty();
    }

    [Fact]
    public async Task AnItemThatIsGone_OrSomebodyElses_IsUnavailable_AndAReadOnlyUserIsToldSo()
    {
        var token = TestContext.Current.CancellationToken;
        await using var tabs = await OpenTwoTabsAsync(token);
        await using var stranger = await database.SignInNewUserAsync(token);
        await using var readOnly = database.CreateServicesFor(tabs.User, isReadOnly: true);

        var gone = await tabs.First.SaveTextAsync(NotesEdit(int.MaxValue, "", "Mine"), token);
        var notMine = await stranger.GetRequiredService<ItemService>().SaveTextAsync(NotesEdit(tabs.ItemId, "", "Mine"), token);
        var refused = await readOnly.GetRequiredService<ItemService>().SaveTextAsync(NotesEdit(tabs.ItemId, "", "Mine"), token);

        gone.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));
        notMine.Should().Be(new ItemTextResult(ChangeOutcome.Unavailable));
        refused.Should().Be(new ItemTextResult(ChangeOutcome.ReadOnly));
        (await ReadAsync(tabs.ItemId, token)).Body.Should().BeEmpty();
    }

    private static ItemTextEdit NotesEdit(int itemId, string original, string current) =>
        new(itemId, new TextEdit(Title, Title), new TextEdit(original, current));

    // One user with an item in the inbox, signed in twice.
    private async Task<TwoTabs> OpenTwoTabsAsync(CancellationToken token)
    {
        var (services, user) = await database.CreateServicesForNewUserAsync(token);
        var item = await services.GetRequiredService<ItemService>().CaptureAsync(Title, token);

        return new TwoTabs(user, item.Id, services, database.CreateServicesFor(user));
    }

    private async Task<Item> ReadAsync(int itemId, CancellationToken token)
    {
        await using var context = database.CreateContext();

        return await context.Items.AsNoTracking().SingleAsync(item => item.Id == itemId, token);
    }

    private sealed record TwoTabs(User User, int ItemId, ServiceProvider FirstServices, ServiceProvider SecondServices) : IAsyncDisposable
    {
        public ItemService First => FirstServices.GetRequiredService<ItemService>();

        public ItemService Second => SecondServices.GetRequiredService<ItemService>();

        public async ValueTask DisposeAsync()
        {
            await FirstServices.DisposeAsync();
            await SecondServices.DisposeAsync();
        }
    }
}