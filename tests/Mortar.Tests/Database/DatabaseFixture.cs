using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Mortar.Infrastructure;

namespace Mortar.Tests.Database;

/// <summary>
/// Creates a database of its own on LocalDB from the scripts under <c>sql/</c>, and drops it when the tests are done.
/// The development database is never touched. A test class gets one built from every script; a test of an upgrade
/// asks for one that stops at an older version (<see cref="AtVersionAsync"/>) and runs the later scripts itself.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    // LocalDB by default; MORTAR_TEST_SQL_SERVER names another server, for a session that cannot reach LocalDB by its name.
    private static readonly string _server =
        $"Server={Environment.GetEnvironmentVariable("MORTAR_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB"};Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _databaseName = $"Mortar_Test_{Guid.NewGuid():N}";
    private readonly int _firstVersion;

    public DatabaseFixture() : this(int.MaxValue)
    {
    }

    private DatabaseFixture(int firstVersion) => _firstVersion = firstVersion;

    /// <summary>
    /// The number of the newest script under <c>sql/</c>.
    /// </summary>
    public static int LatestVersion => Scripts().Max(script => script.Version);

    public string ConnectionString => $"{_server};Database={_databaseName}";

    /// <summary>
    /// The number of the last script that was run against this database.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Creates a database as it was at an older version, built from the scripts up to that one, or with nothing
    /// in it at version 0: <c>await using var database = await DatabaseFixture.AtVersionAsync(1);</c>
    /// </summary>
    public static async Task<DatabaseFixture> AtVersionAsync(int version)
    {
        var database = new DatabaseFixture(version);

        try
        {
            await database.InitializeAsync();
        }
        catch
        {
            // Nobody else knows of the database yet, so nobody else would drop it.
            await database.DisposeAsync();
            throw;
        }

        return database;
    }

    public MortarDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MortarDbContext>().UseSqlServer(ConnectionString).Options;

        return new MortarDbContext(options);
    }

    /// <summary>
    /// Builds Mortar's services over this database, registered as the web project registers them, with nobody
    /// signed in: a service that is asked throws until its <see cref="CurrentUser"/> is told who it works for.
    /// </summary>
    public ServiceProvider CreateServices() => new ServiceCollection().AddLogging().AddMortarServices(ConnectionString).BuildServiceProvider();

    /// <summary>
    /// Creates a user with an inbox, as a first sign-in does, and builds the services with that user signed in.
    /// </summary>
    public async Task<(ServiceProvider Services, User User)> CreateServicesForNewUserAsync(CancellationToken token)
    {
        var key = Guid.NewGuid().ToString("N");
        User user;

        await using (var services = CreateServices())
        {
            var login = new ExternalLogin("test", key, $"User {key}", $"{key}@example.com", null);
            user = await services.GetRequiredService<UserService>().SignInAsync(login, token);
        }

        return (CreateServicesFor(user), user);
    }

    /// <summary>
    /// The same, for a test that has no use for the user: <c>await using var services = await database.SignInNewUserAsync(token);</c>
    /// </summary>
    public async Task<ServiceProvider> SignInNewUserAsync(CancellationToken token) => (await CreateServicesForNewUserAsync(token)).Services;

    /// <summary>
    /// Makes a user a member of a project, without the invitation a person would need.
    /// </summary>
    public async Task AddMemberAsync(int projectId, int userId, ProjectRole role, CancellationToken token)
    {
        await using var context = CreateContext();

        context.ProjectMembers.Add(new ProjectMember { ProjectId = projectId, UserId = userId, Role = role, AddedAt = DateTime.UtcNow });
        await context.SaveChangesAsync(token);
    }

    /// <summary>
    /// Builds the services with an existing user signed in: read only when asked, as the demo's user is.
    /// </summary>
    public ServiceProvider CreateServicesFor(User user, bool isReadOnly = false) =>
        SignIn(new ServiceCollection().AddLogging().AddMortarServices(ConnectionString), user, isReadOnly);

    /// <summary>
    /// The same, with an interceptor on every command these services send to the database, such as
    /// <see cref="BeforeCommand"/>: a test puts another change between a change's read and its write with it.
    /// </summary>
    public ServiceProvider CreateServicesFor(User user, IInterceptor interceptor) => SignIn(Services(interceptor), user);

    /// <summary>
    /// The same, with a clock of the test's own in the place of the system's, such as <see cref="StandingClock"/>,
    /// and with an interceptor when one is given.
    /// </summary>
    public ServiceProvider CreateServicesFor(User user, TimeProvider clock, IInterceptor? interceptor = null) => SignIn(Services(interceptor, clock), user);

    /// <summary>
    /// Waits until a piece of work has ended or waits for a lock in this database, whichever comes first. A test
    /// starts a change that has to wait for another one's lock, and goes on with the other once it does.
    /// </summary>
    public async Task WaitUntilBlockedAsync(Task work, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(work);

        var giveUpAt = DateTime.UtcNow.AddSeconds(10);

        while (!work.IsCompleted && DateTime.UtcNow < giveUpAt)
        {
            var waiting = await ScalarAsync<int>("SELECT COUNT(*) FROM sys.dm_exec_requests WHERE database_id = DB_ID() AND blocking_session_id <> 0");

            if (waiting > 0) return;

            await Task.Delay(20, token);
        }
    }

    public async ValueTask InitializeAsync()
    {
        await ExecuteAsync($"{_server};Database=master", $"CREATE DATABASE [{_databaseName}]");

        // A read takes no lock, as on Azure SQL, where this is on from the start and a read is never the victim of a deadlock.
        await ExecuteAsync($"{_server};Database=master", $"ALTER DATABASE [{_databaseName}] SET READ_COMMITTED_SNAPSHOT ON");
        await UpgradeAsync(_firstVersion);
    }

    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();

        await ExecuteAsync(
            $"{_server};Database=master",
            $"IF DB_ID(N'{_databaseName}') IS NOT NULL BEGIN ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}]; END");
    }

    /// <summary>
    /// Runs the scripts that come after the database's version, in their order, up to the given one or else all of them.
    /// </summary>
    public async Task UpgradeAsync(int toVersion = int.MaxValue)
    {
        foreach (var script in Scripts().Where(script => script.Version > Version && script.Version <= toVersion))
        {
            await ExecuteAsync(await File.ReadAllTextAsync(script.File));
            Version = script.Version;
        }
    }

    /// <summary>
    /// Runs the one script of a number, whatever the database's version: a script that was run already must refuse.
    /// </summary>
    public async Task RunScriptAsync(int version) =>
        await ExecuteAsync(await File.ReadAllTextAsync(Scripts().Single(script => script.Version == version).File));

    /// <summary>
    /// Sends SQL to this database as one command: the rows of an older version, which the model of today cannot write.
    /// </summary>
    public Task ExecuteAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    public async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);

        return (T?)await command.ExecuteScalarAsync();
    }

    // A script's name begins with its number: 001-initial.sql is version 1.
    private static IEnumerable<(int Version, string File)> Scripts() =>
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "sql"), "*.sql")
            .Select(file => (Version: int.Parse(Path.GetFileName(file)[..3], CultureInfo.InvariantCulture), File: file))
            .OrderBy(script => script.Version);

    // Mortar's services over this database. A clock of the test's own is registered first, so that it stands in
    // the place of the system's, which is added only where there is none.
    private ServiceCollection Services(IInterceptor? interceptor = null, TimeProvider? clock = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        if (clock is not null) services.AddSingleton(clock);

        services.AddMortarServices(ConnectionString);

        if (interceptor is not null) services.ConfigureDbContext<MortarDbContext>(options => options.AddInterceptors(interceptor));

        return services;
    }

    // Says who the services work for, as the web project does for a circuit and for a request. A test takes its
    // services from the provider itself, which is one scope: one provider, one user.
    private static ServiceProvider SignIn(IServiceCollection services, User user, bool isReadOnly = false)
    {
        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<CurrentUser>().Set(MortarPrincipal.Create(user, isReadOnly));

        return provider;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}