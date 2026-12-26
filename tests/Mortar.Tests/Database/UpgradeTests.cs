using Microsoft.Data.SqlClient;

namespace Mortar.Tests.Database;

/// <summary>
/// The scripts, run against a database that holds data (<see cref="Version1Data"/>): nothing that was there is
/// lost, and the application of today reads and changes what came out. A new script is run by these tests with
/// no change to them.
/// <para>
/// A script that converts or takes away something is named in <c>_converted</c> and brings tests of its own here,
/// named after it (<c>Script002_...</c>). The model fits the newest version alone, so such a test looks at the
/// database with SQL: it starts from <c>await using var database = await Version1Data.CreateDatabaseAsync();</c>,
/// goes to the script before with <see cref="DatabaseFixture.UpgradeAsync"/>, adds as SQL the rows the file does
/// not hold, runs the script and says what became of them. A second test makes the script fail after its first
/// write, as an index on a column it drops does, and holds a <see cref="DatabaseSnapshot"/> from before against
/// one from after: a script applies completely or not at all. A script that stops at data it cannot convert has
/// a test for each kind of such data, which says that it names what it found and changes nothing.
/// </para>
/// </summary>
public class UpgradeTests(UpgradedDatabase upgraded) : IClassFixture<UpgradedDatabase>
{
    // What the later scripts converted on purpose, a table by its name and a column as Table.Column: each has a
    // test here that says what became of it. The table of the scripts grows with every one, and is counted instead.
    private static readonly string[] _converted = ["SchemaVersions"];

    [Fact]
    public async Task TheScripts_AreAllRecorded_AndLoseNothingThatWasThere()
    {
        var recorded = await upgraded.Database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.SchemaVersions");
        var newest = await upgraded.Database.ScalarAsync<int>("SELECT MAX(Version) FROM dbo.SchemaVersions");

        recorded.Should().Be(DatabaseFixture.LatestVersion);
        newest.Should().Be(DatabaseFixture.LatestVersion);
        Lines(upgraded.After.DifferencesFrom(upgraded.Before, _converted)).Should().BeEmpty("a script keeps every row that was there");
    }

    [Fact]
    public async Task TheOwner_FindsEverythingAsItWas()
    {
        var token = TestContext.Current.CancellationToken;
        var ann = await Version1Data.UserAsync(upgraded.Database, Version1Data.AnnEmail, token);
        await using var services = upgraded.Database.CreateServicesFor(ann);
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var boardQueries = services.GetRequiredService<BoardQueries>();

        var board = await boardQueries.GetAsync(token: token);
        var views = await services.GetRequiredService<ViewService>().GetViewsAsync(token);
        var home = await boardQueries.GetAsync(views[0].Id, token);
        var settings = await services.GetRequiredService<UserSettingsService>().GetAsync(token);
        var counts = await itemQueries.GetOpenCountsAsync(token);
        var starred = await itemQueries.GetStarredAsync(token);
        var archive = await itemQueries.GetArchiveAsync(token);
        var inbox = await itemQueries.GetInboxAsync(token);
        var paint = await itemQueries.GetAsync(starred.Single(item => item.Title == "Buy white paint").Id, token);

        // The cards are in her order, which is not the order they were made in.
        board.Cards.Select(card => card.Name).Should().Equal("Inbox", "Home DIY", "Shopping", "Private notes");
        board.Cards.Select(card => card.Colour).Should().Equal(null, Colour.Ivy, Colour.Sky, null);
        TitlesOn(board, "Home DIY").Should().Equal("Buy white paint", "Fix the gutter");
        TitlesOn(board, "Shopping").Should().Equal("Buy white paint");
        TitlesOn(board, "Private notes").Should().Equal("Diary", "Fix the gutter");

        // The paint is in both projects, with the label "urgent" of each, and Ben added it.
        paint.Should().Match<ItemDetails>(item => item.Body == "Two tins." && !item.IsDone && !item.IsArchived && item.IsStarred && item.AddedBy == "Ben");
        paint!.Projects.Select(project => project.Name).Should().BeEquivalentTo("Shopping", "Home DIY");
        paint.Labels.Select(label => (label.Name, label.Colour)).Should().BeEquivalentTo(new[] { ("urgent", Colour.Sky), ("urgent", Colour.Ivy) });

        // Each card shows the label of its own project: a blue "urgent" on Shopping and a red one on Home DIY.
        Card(board, "Shopping").LabelsOf(paint.Id).Select(label => (label.Name, label.Colour)).Should().Equal(("urgent", Colour.Sky));
        Card(board, "Home DIY").LabelsOf(paint.Id).Select(label => (label.Name, label.Colour)).Should().Equal(("urgent", Colour.Ivy));

        starred.Select(item => item.Title).Should().BeEquivalentTo("Buy white paint", "Diary");
        archive.Should().ContainSingle().Which.Should().Match<ItemSummary>(item => item.Title == "Old receipts" && item.IsDone && item.Labels.Single().Name == "soon");
        inbox.Should().ContainSingle().Which.Should().Match<ItemSummary>(item => item.Title == "Sort the post" && item.Labels.Single().Name == "idea");

        // The paint counts once under "urgent", and the gutter, which is done, not at all. The inbox has a count of its own.
        counts.Should().Match<OpenCounts>(open => open.Inbox == 1 && open.Starred == 2 && open.Archived == 1);
        counts.OfLabel("urgent").Should().Be(1);
        board.Cards.Skip(1).Select(card => counts.OfProject(card.ProjectId)).Should().Equal(1, 1, 1);

        views.Select(view => view.Name).Should().Equal("Home", "Quiet");
        views[0].Projects.Select(project => project.Name).Should().BeEquivalentTo("Home DIY", "Shopping");
        views[1].Projects.Select(project => project.Name).Should().BeEquivalentTo("Private notes");
        settings.Should().BeEquivalentTo(new { PrimaryColour = (Colour?)Colour.Leaf, CardLabels = CardLabelDisplay.Dots, CardLayout = CardLayout.Wide, Density = Density.Cosy, CardsViewId = (int?)views[0].Id });

        // Her view "Home" stands as she arranged it for two columns, Shopping above Home DIY, which is not her
        // default order, and has no arrangement of its own for another width.
        home.IsArranged(2).Should().BeTrue();
        home.ColumnsFor(2).Select(column => string.Join(", ", column.Select(card => card.Name))).Should().Equal("Inbox", "Shopping, Home DIY");
        home.IsArranged(3).Should().BeFalse();
    }

    [Fact]
    public async Task AMember_FindsTheSharedProjectsAsTheyWere_AndNothingElseOfTheOwners()
    {
        var token = TestContext.Current.CancellationToken;
        var ben = await Version1Data.UserAsync(upgraded.Database, Version1Data.BenEmail, token);
        await using var services = upgraded.Database.CreateServicesFor(ben);
        var itemQueries = services.GetRequiredService<ItemQueries>();
        var diaryId = await upgraded.Database.ScalarAsync<int>("SELECT Id FROM dbo.Items WHERE Title = N'Diary'");

        var board = await services.GetRequiredService<BoardQueries>().GetAsync(token: token);
        var views = await services.GetRequiredService<ViewService>().GetViewsAsync(token);
        var settings = await services.GetRequiredService<UserSettingsService>().GetAsync(token);
        var counts = await itemQueries.GetOpenCountsAsync(token);
        var starred = await itemQueries.GetStarredAsync(token);
        var archive = await itemQueries.GetArchiveAsync(token);
        var gutter = await itemQueries.GetAsync(board.ItemsOn(Card(board, "Home DIY")).Single(item => item.Title == "Fix the gutter").Id, token);

        // His own order: the shared Shopping first, his Garden, and the shared Home DIY last.
        board.Cards.Select(card => card.Name).Should().Equal("Inbox", "Shopping", "Garden", "Home DIY");
        board.Cards.Select(card => card.Role).Should().Equal(ProjectRole.Owner, ProjectRole.Editor, ProjectRole.Owner, ProjectRole.Viewer);
        TitlesOn(board, "Home DIY").Should().Equal("Buy white paint", "Fix the gutter");
        TitlesOn(board, "Garden").Should().Equal("Plant the tulips");

        // He edits Shopping and only looks at Home DIY, and may change an item that an edited project holds: the
        // paint, which is in both, and not the gutter.
        board.Cards.Select(card => card.CanEdit).Should().Equal(true, true, true, false);
        board.ItemsOn(Card(board, "Home DIY")).Select(item => item.CanChange).Should().Equal(true, false);

        // Of an item that is also in a private project he sees the shared one alone, and a private item not at all.
        gutter!.Projects.Select(project => project.Name).Should().Equal("Home DIY");
        (await itemQueries.GetAsync(diaryId, token)).Should().BeNull();

        // His stars are his own: the paint has one of each of them, the diary only Ann's.
        starred.Select(item => item.Title).Should().BeEquivalentTo("Buy white paint", "Plant the tulips");

        // The archive holds his own item and the one of the shared project.
        archive.Select(item => item.Title).Should().Equal("Call the plumber", "Old receipts");
        counts.Should().Match<OpenCounts>(open => open.Inbox == 0 && open.Starred == 2 && open.Archived == 2);
        counts.OfLabel("urgent").Should().Be(1);

        views.Should().ContainSingle().Which.Projects.Select(project => project.Name).Should().BeEquivalentTo("Shopping", "Garden");

        // The empty object, which every user starts with, reads as a user who chose nothing.
        settings.Should().BeEquivalentTo(new UserSettings());
    }

    [Fact]
    public async Task TheApplication_ChangesWhatTheScriptsLeft()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await Version1Data.CreateDatabaseAsync();
        await database.UpgradeAsync();
        var ann = await Version1Data.UserAsync(database, Version1Data.AnnEmail, token);
        var ben = await Version1Data.UserAsync(database, Version1Data.BenEmail, token);
        await using var annServices = database.CreateServicesFor(ann);
        await using var benServices = database.CreateServicesFor(ben);
        var annQueries = annServices.GetRequiredService<ItemQueries>();
        var benItems = benServices.GetRequiredService<ItemService>();
        var board = await annServices.GetRequiredService<BoardQueries>().GetAsync(token: token);
        var shopping = Card(board, "Shopping").ProjectId;
        var homeDiy = Card(board, "Home DIY").ProjectId;
        var paint = board.ItemsOn(Card(board, "Shopping")).Single();

        // An editor saves the notes of an item that was there and adds one to the owner's project; the owner
        // deletes a project, which sends the item that was in it alone to her inbox.
        var saved = await benItems.SaveTextAsync(new ItemTextEdit(paint.Id, new TextEdit(paint.Title, paint.Title), new TextEdit(paint.Body, "Three tins.")), token);
        var added = await benItems.CaptureAsync("Brushes", shopping, token);
        await annServices.GetRequiredService<ProjectService>().DeleteAsync(Card(board, "Private notes").ProjectId, token);

        saved.Should().Be(new ItemTextResult(ChangeOutcome.Saved, "Buy white paint", "Three tins."));
        added.OwnerId.Should().Be(ann.Id);
        (await annQueries.GetAsync(added.Id, token))!.AddedBy.Should().Be(ben.DisplayName);
        (await annQueries.GetAsync(paint.Id, token)).Should().Match<ItemDetails>(item => item.Body == "Three tins." && item.Labels.Count == 2 && item.Projects.Count == 2);
        (await annQueries.GetInboxAsync(token)).Select(item => item.Title).Should().BeEquivalentTo("Sort the post", "Diary");
        (await annQueries.GetProjectItemsAsync(homeDiy, token)).Select(item => item.Title).Should().BeEquivalentTo("Buy white paint", "Fix the gutter");
        (await annQueries.GetProjectItemsAsync(shopping, token)).Select(item => item.Title).Should().BeEquivalentTo("Buy white paint", "Brushes");
    }

    [Fact]
    public async Task TheFirstScript_ThatFails_LeavesNothingOfItself()
    {
        await using var database = await DatabaseFixture.AtVersionAsync(0);

        // A table of a name the script gives one of its own stands in the way, and the script meets it after it made most of the others.
        await database.ExecuteAsync("CREATE TABLE dbo.CardArrangements (Id int NOT NULL);");
        var firstRun = () => database.UpgradeAsync(1);

        await firstRun.Should().ThrowAsync<SqlException>();

        database.Version.Should().Be(0);
        (await database.ScalarAsync<string>("SELECT STRING_AGG(name, N', ') FROM sys.tables")).Should().Be("CardArrangements", "a script applies completely or not at all");
    }

    [Fact]
    public async Task AScript_RunASecondTime_Refuses_AndChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;

        for (var version = 1; version <= DatabaseFixture.LatestVersion; version++)
        {
            var scriptVersion = version;
            var again = () => upgraded.Database.RunScriptAsync(scriptVersion);

            (await again.Should().ThrowAsync<SqlException>()).WithMessage($"Schema version {scriptVersion} is already applied*");
        }

        Lines((await DatabaseSnapshot.TakeAsync(upgraded.Database, token)).DifferencesFrom(upgraded.After)).Should().BeEmpty("a script that refuses changes nothing");
    }

    private static BoardCard Card(Board board, string projectName) => board.Cards.Single(card => card.Name == projectName);

    private static IEnumerable<string> TitlesOn(Board board, string projectName) =>
        board.ItemsOn(Card(board, projectName)).Select(item => item.Title);

    // As one text, so that a failure names every difference and not the first alone.
    private static string Lines(IReadOnlyList<string> differences) => string.Join(Environment.NewLine, differences);
}