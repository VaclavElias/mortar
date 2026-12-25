using Microsoft.Data.SqlClient;

namespace Mortar.Tests.Services;

public class DatabaseErrorsTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    // The table is locked, so the query is still running when it is cancelled, as when a page is left while it loads.
    [Fact]
    public async Task AQueryCancelledWhileItRuns_IsTakenForACancelledOne()
    {
        var token = TestContext.Current.CancellationToken;
        await using var services = await database.SignInNewUserAsync(token);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(token);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(token);
        await using var lockItems = new SqlCommand("SELECT COUNT(*) FROM Items WITH (TABLOCKX, HOLDLOCK)", connection, transaction);
        await lockItems.ExecuteScalarAsync(token);

        using var leaving = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var load = () => services.GetRequiredService<ItemService>().GetInboxAsync(leaving.Token);

        var exception = (await load.Should().ThrowAsync<Exception>()).Which;
        (exception is OperationCanceledException || DatabaseErrors.IsCancelledQuery(exception)).Should().BeTrue($"it was {exception}");
    }

    [Fact]
    public async Task AnyOtherErrorOfTheDatabase_IsNot()
    {
        var divide = () => database.ScalarAsync<int>("SELECT 1 / 0");

        var exception = (await divide.Should().ThrowAsync<SqlException>()).Which;
        DatabaseErrors.IsCancelledQuery(exception).Should().BeFalse();
        DatabaseErrors.IsCancelledQuery(new InvalidOperationException()).Should().BeFalse();
    }
}