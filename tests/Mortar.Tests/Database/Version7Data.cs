namespace Mortar.Tests.Database;

/// <summary>
/// A database as it was at version 7, the last one before M3, with the rows of <c>version-7-data.sql</c> in it:
/// what a test of an upgrade starts from. The names here are those of that file.
/// </summary>
public static class Version7Data
{
    public const int Version = 7;

    public const string AnnEmail = "ann@example.com";
    public const string BenEmail = "ben@example.com";

    /// <summary>
    /// How many items the file holds.
    /// </summary>
    public const int ItemCount = 7;

    /// <summary>
    /// Creates a database at version 7 that holds the data, for a test to run the later scripts against:
    /// <c>await using var database = await Version7Data.CreateDatabaseAsync();</c>
    /// </summary>
    public static async Task<DatabaseFixture> CreateDatabaseAsync()
    {
        var database = await DatabaseFixture.AtVersionAsync(Version);

        try
        {
            await database.ExecuteAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Database", "version-7-data.sql")));
        }
        catch
        {
            // Nobody else knows of the database yet, so nobody else would drop it.
            await database.DisposeAsync();
            throw;
        }

        return database;
    }

    /// <summary>
    /// The user of an email address, to sign in with <see cref="DatabaseFixture.CreateServicesFor(User, bool)"/>.
    /// Only a database that every script was run against can be asked: the model is that of the newest version.
    /// </summary>
    public static async Task<User> UserAsync(DatabaseFixture database, string email, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(database);

        await using var context = database.CreateContext();

        return await context.Users.AsNoTracking().SingleAsync(user => user.Email == email, token);
    }
}