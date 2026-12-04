using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Mortar.Infrastructure;

namespace Mortar.Tests.Database;

/// <summary>
/// Creates a database of its own on LocalDB from the scripts under <c>sql/</c>, and drops it when the tests are done.
/// The development database is never touched.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private const string Server = @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _databaseName = $"Mortar_Test_{Guid.NewGuid():N}";

    public string ConnectionString => $"{Server};Database={_databaseName}";

    public MortarDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<MortarDbContext>().UseSqlServer(ConnectionString).Options;

        return new MortarDbContext(options);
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