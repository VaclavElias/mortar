using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Mortar.Infrastructure;

namespace Mortar.Tests.Database;

/// <summary>
/// Creates a database of its own on LocalDB from the scripts under <c>sql/</c>, and drops it when the tests are done.
/// The development database is never touched.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    // LocalDB by default; MORTAR_TEST_SQL_SERVER names another server, for a session that cannot reach LocalDB by its name.
    private static readonly string _server =
        $"Server={Environment.GetEnvironmentVariable("MORTAR_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB"};Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _databaseName = $"Mortar_Test_{Guid.NewGuid():N}";

    public string ConnectionString => $"{_server};Database={_databaseName}";

    public MortarDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MortarDbContext>().UseSqlServer(ConnectionString).Options;

        return new MortarDbContext(options);
    }

    /// <summary>
    /// Builds Mortar's services over this database, registered as the web project registers them.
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
        new ServiceCollection()
            .AddLogging()
            .AddMortarServices(ConnectionString)
            .AddScoped<AuthenticationStateProvider>(_ => new SignedInUser(user, isReadOnly))
            .BuildServiceProvider();

    /// <summary>
    /// The same, with an interceptor on every command these services send to the database, such as
    /// <see cref="BeforeCommand"/>: a test puts another change between a change's read and its write with it.
    /// </summary>
    public ServiceProvider CreateServicesFor(User user, IInterceptor interceptor) =>
        new ServiceCollection()
            .AddLogging()
            .AddMortarServices(ConnectionString)
            .ConfigureDbContext<MortarDbContext>(options => options.AddInterceptors(interceptor))
            .AddScoped<AuthenticationStateProvider>(_ => new SignedInUser(user))
            .BuildServiceProvider();

    public async ValueTask InitializeAsync()
    {
        await ExecuteAsync($"{_server};Database=master", $"CREATE DATABASE [{_databaseName}]");

        var scripts = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "sql"), "*.sql").Order(StringComparer.Ordinal);

        foreach (var script in scripts)
        {
            await ExecuteAsync(ConnectionString, await File.ReadAllTextAsync(script));
        }
    }

    public async ValueTask DisposeAsync()
    {
        SqlConnection.ClearAllPools();

        await ExecuteAsync(
            $"{_server};Database=master",
            $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}]");
    }

    public async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);

        return (T?)await command.ExecuteScalarAsync();
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}