using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mortar.Domain;
using Mortar.Infrastructure;
using Mortar.Services;

namespace Mortar.Tests.Database;

/// <summary>
/// Creates a database of its own on LocalDB from the scripts under <c>sql/</c>, and drops it when the tests are done.
/// The development database is never touched.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    // LocalDB by default; MORTAR_TEST_SQL_SERVER names another server, for a session that cannot reach LocalDB by its name.
    private static readonly string Server =
        $"Server={Environment.GetEnvironmentVariable("MORTAR_TEST_SQL_SERVER") ?? @"(localdb)\MSSQLLocalDB"};Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _databaseName = $"Mortar_Test_{Guid.NewGuid():N}";

    public string ConnectionString => $"{Server};Database={_databaseName}";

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

        var signedIn = new ServiceCollection()
            .AddLogging()
            .AddMortarServices(ConnectionString)
            .AddScoped<AuthenticationStateProvider>(_ => new SignedInUser(user))
            .BuildServiceProvider();

        return (signedIn, user);
    }

    public async ValueTask InitializeAsync()
    {
        await ExecuteAsync($"{Server};Database=master", $"CREATE DATABASE [{_databaseName}]");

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
            $"{Server};Database=master",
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