using Microsoft.Data.SqlClient;

namespace Mortar.Tests.Database;

/// <summary>
/// The scripts after version 7, run against a database that holds data (<see cref="Version7Data"/>): nothing that
/// was there is lost, and the application of today reads and changes what came out. A script that converts
/// something brings a test of its own, against a database that stops at that script and is looked at with SQL,
/// since the model fits the newest version alone; <c>Script008...</c> and <c>Script009...</c> are the pattern,
/// <c>Script010...</c> for a script that stops at data it cannot convert, and <c>Script011...</c> for one that
/// drops what an earlier script left to compare with: it says what was written between the two is still there.
/// </summary>
public class UpgradeTests(UpgradedDatabase upgraded) : IClassFixture<UpgradedDatabase>
{
    // What the later scripts converted on purpose, a table by its name and a column as Table.Column: each has a
    // test here that says what became of it. The table of the scripts grows with every one, and is counted instead.
    private static readonly string[] _converted = ["SchemaVersions", "Projects.Position", "ProjectMembers.Position", "Items.IsDone", "Items.IsArchived", "ItemLabels"];

    // Every label that is on an item, with the project it is on it in, as one line.
    private const string LabelsOnItemsSql = """
        SELECT STRING_AGG(CONCAT(item.Title, N' / ', project.Name, N' / ', label.Name), N'; ') WITHIN GROUP (ORDER BY item.Title, project.Name, label.Name)
        FROM dbo.ItemProjectLabels AS used
        JOIN dbo.Items AS item ON item.Id = used.ItemId
        JOIN dbo.Projects AS project ON project.Id = used.ProjectId
        JOIN dbo.Labels AS label ON label.Id = used.LabelId AND label.ProjectId = used.ProjectId
        """;

    [Fact]
    public async Task TheLaterScripts_AreAllRecorded_AndLoseNothingThatWasThere()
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
        var ann = await Version7Data.UserAsync(upgraded.Database, Version7Data.AnnEmail, token);
        await using var services = upgraded.Database.CreateServicesFor(ann);
        var itemQueries = services.GetRequiredService<ItemQueries>();

        var board = await services.GetRequiredService<BoardQueries>().GetAsync(token: token);
        var views = await services.GetRequiredService<ViewService>().GetViewsAsync(token);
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
    }

    [Fact]
    public async Task AMember_FindsTheSharedProjectsAsTheyWere_AndNothingElseOfTheOwners()
    {
        var token = TestContext.Current.CancellationToken;
        var ben = await Version7Data.UserAsync(upgraded.Database, Version7Data.BenEmail, token);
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

        // The empty object of script 002 reads as a user who chose nothing.
        settings.Should().BeEquivalentTo(new UserSettings());
    }

    [Fact]
    public async Task TheApplication_ChangesWhatWasConverted()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync();
        var ann = await Version7Data.UserAsync(database, Version7Data.AnnEmail, token);
        var ben = await Version7Data.UserAsync(database, Version7Data.BenEmail, token);
        await using var annServices = database.CreateServicesFor(ann);
        await using var benServices = database.CreateServicesFor(ben);
        var annQueries = annServices.GetRequiredService<ItemQueries>();
        var benItems = benServices.GetRequiredService<ItemService>();
        var board = await annServices.GetRequiredService<BoardQueries>().GetAsync(token: token);
        var shopping = Card(board, "Shopping").ProjectId;
        var homeDiy = Card(board, "Home DIY").ProjectId;
        var paint = board.ItemsOn(Card(board, "Shopping")).Single();

        // An editor saves the notes of a converted item and adds one to the owner's project; the owner deletes a
        // project, which sends the item that was in it alone to her inbox.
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
    public async Task Script008_GivesEveryItemAVersionOfItsOwn_AndWhatTheVersionBeforeWritesStillGoesIn()
    {
        await using var database = await Version7Data.CreateDatabaseAsync();

        await database.UpgradeAsync(8);
        var versions = await database.ScalarAsync<int>("SELECT COUNT(DISTINCT Version) FROM dbo.Items");
        var versionOfThePost = await database.ScalarAsync<byte[]>("SELECT Version FROM dbo.Items WHERE Title = N'Sort the post'");

        // The script says that the application of version 7 keeps running after it: an item added and one ticked
        // as that application writes them, with nothing said of the new column.
        await database.ExecuteAsync("""
            INSERT INTO dbo.Items (OwnerId, CreatedById, Title, Body, IsDone, IsArchived, CreatedAt, UpdatedAt)
            SELECT Id, Id, N'Added by the version before', N'', 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME() FROM dbo.Users WHERE Email = N'ann@example.com';

            UPDATE dbo.Items SET IsDone = 1 WHERE Title = N'Sort the post';
            """);

        versions.Should().Be(Version7Data.ItemCount);
        (await database.ScalarAsync<int>("SELECT COUNT(DISTINCT Version) FROM dbo.Items")).Should().Be(Version7Data.ItemCount + 1);
        (await database.ScalarAsync<byte[]>("SELECT Version FROM dbo.Items WHERE Title = N'Sort the post'")).Should().NotEqual(versionOfThePost);
    }

    [Fact]
    public async Task Script009_WritesEachUsersCardsInTheOrderTheBoardHadThem_AndTakesTheTwoPositionsAway()
    {
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(8);

        // What the file does not hold. Cara's inbox has a place that is not 0, two of her projects and a project
        // shared with her have the same place, and the yard, made last, has the first. Dan has an inbox alone.
        // The board of version 8 had the inbox first, then the cards by their place, and of equals the project made first.
        await database.ExecuteAsync("""
            DECLARE @day datetime2(3) = '2026-12-03T09:00:00';

            INSERT INTO dbo.Users (DisplayName, Email, AvatarUrl, CreatedAt, Settings) VALUES (N'Cara', N'cara@example.com', NULL, @day, N'{}');
            DECLARE @cara int = SCOPE_IDENTITY();

            INSERT INTO dbo.Users (DisplayName, Email, AvatarUrl, CreatedAt, Settings) VALUES (N'Dan', N'dan@example.com', NULL, @day, N'{}');
            DECLARE @dan int = SCOPE_IDENTITY();

            INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@cara, N'Kitchen', 0, @day, NULL, 5);
            INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@cara, N'Loft', 0, @day, NULL, 5);
            INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@cara, N'Inbox', 1, @day, NULL, 9);
            INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@cara, N'Yard', 0, @day, NULL, 1);
            INSERT INTO dbo.Projects (OwnerId, Name, IsInbox, CreatedAt, Colour, Position) VALUES (@dan, N'Inbox', 1, @day, NULL, 0);

            INSERT INTO dbo.ProjectMembers (ProjectId, UserId, Role, Position, AddedAt)
            SELECT Id, @cara, N'Viewer', 5, @day FROM dbo.Projects WHERE Name = N'Shopping';
            """);

        await database.UpgradeAsync(9);

        (await DefaultOrderAsync("ann@example.com")).Should().Be("Inbox, Home DIY, Shopping, Private notes");
        (await DefaultOrderAsync("ben@example.com")).Should().Be("Inbox, Shopping, Garden, Home DIY");
        (await DefaultOrderAsync("cara@example.com")).Should().Be("Inbox, Yard, Shopping, Kitchen, Loft");
        (await DefaultOrderAsync("dan@example.com")).Should().Be("Inbox");

        // One row for each user, the default order of all the cards, as one column that the application reads.
        var text = await database.ScalarAsync<string>("SELECT Columns FROM dbo.CardArrangements AS a JOIN dbo.Users AS u ON u.Id = a.UserId WHERE u.Email = N'cara@example.com'");

        ArrangedColumns.Read(text).Should().ContainSingle().Which.Should().HaveCount(5);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.CardArrangements")).Should().Be(4);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.CardArrangements WHERE ViewId IS NOT NULL OR ColumnCount IS NOT NULL")).Should().Be(0);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE COLUMN_NAME = N'Position' AND TABLE_NAME IN (N'Projects', N'ProjectMembers')")).Should().Be(0);

        // The names of a user's default order, from the first card to the last.
        Task<string?> DefaultOrderAsync(string email) => database.ScalarAsync<string>($"""
            SELECT STRING_AGG(project.Name, N', ') WITHIN GROUP (ORDER BY CONVERT(int, place.[key]))
            FROM dbo.CardArrangements AS arrangement
            JOIN dbo.Users AS owner ON owner.Id = arrangement.UserId
            CROSS APPLY OPENJSON(arrangement.Columns, N'$[0]') AS place
            JOIN dbo.Projects AS project ON project.Id = CONVERT(int, place.[value])
            WHERE owner.Email = N'{email}' AND arrangement.ViewId IS NULL AND arrangement.ColumnCount IS NULL
            """);
    }

    [Fact]
    public async Task Script009_ThatCannotTakeAPositionAway_LeavesTheOrderWhereItWas_AndNoTableOfItsOwn()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(8);

        // A column that an index is on cannot be dropped: the script fails after it wrote the default orders.
        await database.ExecuteAsync("CREATE INDEX IX_InTheWay ON dbo.ProjectMembers (Position);");
        var before = await DatabaseSnapshot.TakeAsync(database, token);
        var upgrade = () => database.UpgradeAsync(9);

        await upgrade.Should().ThrowAsync<SqlException>();

        database.Version.Should().Be(8);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = N'CardArrangements'")).Should().Be(0);
        (await database.ScalarAsync<int>("SELECT MAX(Version) FROM dbo.SchemaVersions")).Should().Be(8);
        Lines((await DatabaseSnapshot.TakeAsync(database, token)).DifferencesFrom(before)).Should().BeEmpty("a script applies completely or not at all");
    }

    [Fact]
    public async Task Script010_GivesEveryPlaceItsOwner_AndCopiesEveryLabelToThePlaceInItsProject_AndLeavesItemLabels()
    {
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(9);
        var places = await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.ItemProjects");

        await database.UpgradeAsync(10);

        // Every place names the owner of its item, who is the owner of its project too.
        var owned = await database.ScalarAsync<int>("""
            SELECT COUNT(*)
            FROM dbo.ItemProjects AS place
            JOIN dbo.Items AS item ON item.Id = place.ItemId AND item.OwnerId = place.OwnerId
            JOIN dbo.Projects AS project ON project.Id = place.ProjectId AND project.OwnerId = place.OwnerId
            """);

        // Each label is on its item in the label's own project: the paint has the "urgent" of each of its two.
        var labels = await database.ScalarAsync<string>(LabelsOnItemsSql);

        places.Should().Be(9);
        owned.Should().Be(9);
        labels.Should().Be("Buy white paint / Home DIY / urgent; Buy white paint / Shopping / urgent; Fix the gutter / Home DIY / urgent; Old receipts / Shopping / soon; Plant the tulips / Garden / spring; Sort the post / Inbox / idea");
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.ItemLabels")).Should().Be(6, "the table the version before reads is left for a later script");

        // The script says that the application before it is stopped first: a place written as that application
        // writes one names no owner, and is refused.
        var olderWrite = () => database.ExecuteAsync("""
            INSERT INTO dbo.ItemProjects (ItemId, ProjectId)
            SELECT item.Id, project.Id FROM dbo.Items AS item CROSS JOIN dbo.Projects AS project WHERE item.Title = N'Diary' AND project.Name = N'Shopping';
            """);

        (await olderWrite.Should().ThrowAsync<SqlException>()).WithMessage("*OwnerId*");
    }

    // What the tables of version 9 could hold and the keys of script 010 cannot: the script does not guess what
    // was meant, it says what it found and changes nothing.
    [Theory]
    [InlineData("INSERT INTO dbo.ItemProjects (ItemId, ProjectId) SELECT item.Id, project.Id FROM dbo.Items AS item CROSS JOIN dbo.Projects AS project WHERE item.Title = N'Plant the tulips' AND project.Name = N'Shopping';", "An item is in a project of another owner than its own*")]
    [InlineData("INSERT INTO dbo.ItemLabels (ItemId, LabelId) SELECT item.Id, label.Id FROM dbo.Items AS item CROSS JOIN dbo.Labels AS label WHERE item.Title = N'Sort the post' AND label.Name = N'spring';", "A label is on an item that is not in the label's project*")]
    public async Task Script010_ThatFindsALinkItsKeysWouldRefuse_SaysSo_AndChangesNothing(string wrongLink, string message)
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(9);
        await database.ExecuteAsync(wrongLink);
        var before = await DatabaseSnapshot.TakeAsync(database, token);
        var upgrade = () => database.UpgradeAsync(10);

        (await upgrade.Should().ThrowAsync<SqlException>()).WithMessage(message);

        database.Version.Should().Be(9);
        (await database.ScalarAsync<int>("SELECT MAX(Version) FROM dbo.SchemaVersions")).Should().Be(9);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = N'ItemProjectLabels'")).Should().Be(0);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = N'ItemProjects' AND COLUMN_NAME = N'OwnerId'")).Should().Be(0);
        Lines((await DatabaseSnapshot.TakeAsync(database, token)).DifferencesFrom(before)).Should().BeEmpty("a script applies completely or not at all");
    }

    [Fact]
    public async Task Script011_SaysWhenWhatIsDoneOrArchivedWasLastChanged_AndTakesTheTwoBitsAndItemLabelsAway()
    {
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(10);

        // What the two bits say, in the words the times are read with below.
        var bits = await database.ScalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(Title, N': ', IIF(IsDone = 1, N'done at its last change', N'open'), IIF(IsArchived = 1, N', archived at its last change', N'')), N'; ') WITHIN GROUP (ORDER BY Title)
            FROM dbo.Items
            """);

        await database.UpgradeAsync(11);

        // Nothing said when an item was ticked or put away: the time of its last change is the estimate.
        var times = await database.ScalarAsync<string>("""
            SELECT STRING_AGG(CONCAT(Title, N': ',
                CASE WHEN DoneAt IS NULL THEN N'open' WHEN DoneAt = UpdatedAt THEN N'done at its last change' ELSE N'done at another time' END,
                CASE WHEN ArchivedAt IS NULL THEN N'' WHEN ArchivedAt = UpdatedAt THEN N', archived at its last change' ELSE N', archived at another time' END), N'; ') WITHIN GROUP (ORDER BY Title)
            FROM dbo.Items
            """);

        times.Should().Be(bits);
        times.Should().Be("Buy white paint: open; Call the plumber: open, archived at its last change; Diary: open; Fix the gutter: done at its last change; Old receipts: done at its last change, archived at its last change; Plant the tulips: open; Sort the post: open");

        // The two columns went with their defaults and with the index that named one, which is made again on the time.
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = N'Items' AND COLUMN_NAME IN (N'IsDone', N'IsArchived')")).Should().Be(0);
        (await database.ScalarAsync<string>("SELECT STRING_AGG(name, N', ') WITHIN GROUP (ORDER BY name) FROM sys.default_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Items')")).Should().Be("DF_Items_Body");
        (await database.ScalarAsync<string>("SELECT STRING_AGG(name, N', ') WITHIN GROUP (ORDER BY name) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Items') AND name LIKE N'IX[_]%'")).Should().Be("IX_Items_OwnerId_ArchivedAt");
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = N'ItemLabels'")).Should().Be(0);
    }

    // After script 010 the application writes labels to the new table alone, and ItemLabels stands still: what was
    // put on and taken off since is in the new table only, and is there as it was once ItemLabels is gone.
    [Fact]
    public async Task Script011_KeepsTheLabelsPutOnAndTakenOffSinceScript010_WhichItemLabelsNeverHeardOf()
    {
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(10);

        // As the application of version 10 writes them: "soon" goes on the paint in Shopping, and the gutter loses its label.
        await database.ExecuteAsync("""
            INSERT INTO dbo.ItemProjectLabels (ItemId, ProjectId, LabelId)
            SELECT place.ItemId, place.ProjectId, label.Id
            FROM dbo.ItemProjects AS place
            JOIN dbo.Items AS item ON item.Id = place.ItemId
            JOIN dbo.Labels AS label ON label.ProjectId = place.ProjectId
            WHERE item.Title = N'Buy white paint' AND label.Name = N'soon';

            DELETE used FROM dbo.ItemProjectLabels AS used JOIN dbo.Items AS item ON item.Id = used.ItemId WHERE item.Title = N'Fix the gutter';
            """);

        await database.UpgradeAsync(11);

        (await database.ScalarAsync<string>(LabelsOnItemsSql)).Should().Be("Buy white paint / Home DIY / urgent; Buy white paint / Shopping / soon; Buy white paint / Shopping / urgent; Old receipts / Shopping / soon; Plant the tulips / Garden / spring; Sort the post / Inbox / idea");
    }

    [Fact]
    public async Task Script011_ThatCannotTakeAColumnAway_LeavesTheTwoBitsAndItemLabels_AndWritesNoTime()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await Version7Data.CreateDatabaseAsync();
        await database.UpgradeAsync(10);

        // A column that an index is on cannot be dropped: the script fails after it wrote the two times.
        await database.ExecuteAsync("CREATE INDEX IX_InTheWay ON dbo.Items (IsDone);");
        var before = await DatabaseSnapshot.TakeAsync(database, token);
        var upgrade = () => database.UpgradeAsync(11);

        await upgrade.Should().ThrowAsync<SqlException>();

        database.Version.Should().Be(10);
        (await database.ScalarAsync<int>("SELECT MAX(Version) FROM dbo.SchemaVersions")).Should().Be(10);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = N'Items' AND COLUMN_NAME IN (N'DoneAt', N'ArchivedAt')")).Should().Be(0);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Items') AND name = N'IX_Items_OwnerId_IsArchived'")).Should().Be(1);
        (await database.ScalarAsync<int>("SELECT COUNT(*) FROM dbo.ItemLabels")).Should().Be(6);
        Lines((await DatabaseSnapshot.TakeAsync(database, token)).DifferencesFrom(before)).Should().BeEmpty("a script applies completely or not at all");
    }

    [Fact]
    public async Task AScriptThatFails_LeavesTheDataAndTheVersionAsTheyWere()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await Version7Data.CreateDatabaseAsync();

        // Script 008 cannot add its column where one of that name stands already.
        await database.ExecuteAsync("ALTER TABLE dbo.Items ADD Version int NULL;");
        var before = await DatabaseSnapshot.TakeAsync(database, token);
        var upgrade = () => database.UpgradeAsync(8);

        await upgrade.Should().ThrowAsync<SqlException>();

        database.Version.Should().Be(Version7Data.Version);
        Lines((await DatabaseSnapshot.TakeAsync(database, token)).DifferencesFrom(before)).Should().BeEmpty("a script applies completely or not at all");
    }

    [Fact]
    public async Task ALaterScript_RunASecondTime_Refuses_AndChangesNothing()
    {
        var token = TestContext.Current.CancellationToken;

        for (var version = Version7Data.Version + 1; version <= DatabaseFixture.LatestVersion; version++)
        {
            var scriptVersion = version;
            var again = () => upgraded.Database.RunScriptAsync(scriptVersion);

            (await again.Should().ThrowAsync<SqlException>()).WithMessage($"Schema version {scriptVersion} is already applied.*");
        }

        Lines((await DatabaseSnapshot.TakeAsync(upgraded.Database, token)).DifferencesFrom(upgraded.After)).Should().BeEmpty("a script that refuses changes nothing");
    }

    private static BoardCard Card(Board board, string projectName) => board.Cards.Single(card => card.Name == projectName);

    private static IEnumerable<string> TitlesOn(Board board, string projectName) =>
        board.ItemsOn(Card(board, projectName)).Select(item => item.Title);

    // As one text, so that a failure names every difference and not the first alone.
    private static string Lines(IReadOnlyList<string> differences) => string.Join(Environment.NewLine, differences);
}