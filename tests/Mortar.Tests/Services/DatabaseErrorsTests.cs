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
        // The database reads by snapshot, so a read waits for no row that is being written: what it does wait for
        // is a change of the table itself, which this begins and never commits.
        await using var lockItems = new SqlCommand("ALTER TABLE dbo.Items SET (LOCK_ESCALATION = AUTO)", connection, transaction);
        await lockItems.ExecuteNonQueryAsync(token);

        using var leaving = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var load = () => services.GetRequiredService<ItemQueries>().GetInboxAsync(leaving.Token);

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