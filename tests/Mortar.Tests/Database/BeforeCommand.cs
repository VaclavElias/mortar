using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Mortar.Tests.Database;

/// <summary>
/// Runs a piece of work just before a matching command is sent to the database. A test gives it the write of one
/// change and, as the work, a second change made through other services: the second is then stored after the first
/// has read and before it writes, which two tasks started together would do only by chance. The work is awaited,
/// so it has to be one that can finish before the first change writes: one that waits for a lock the first
/// change holds would wait for ever. Such a change is started in the work and awaited by the test afterwards,
/// the work going on once the change waits (<see cref="DatabaseFixture.WaitUntilBlockedAsync"/>).
/// </summary>
/// <param name="isMatch">Says of a command's text whether it is the one to wait for.</param>
/// <param name="work">What to do before the command goes.</param>
/// <param name="times">Before how many matching commands the work is done, the first ones.</param>
public sealed class BeforeCommand(Func<string, bool> isMatch, Func<Task> work, int times = 1) : DbCommandInterceptor
{
    /// <summary>
    /// How many commands matched so far.
    /// </summary>
    public int Matches { get; private set; }

    /// <summary>
    /// A command that writes to an item's row, sent by a save of tracked items or as one statement.
    /// </summary>
    public static bool IsItemUpdate(string commandText) =>
        commandText.Contains("UPDATE", StringComparison.Ordinal) && commandText.Contains("[Items]", StringComparison.Ordinal);

    /// <summary>
    /// A command with an insert in it that names the table: a row added there, by itself or among the writes of one save.
    /// </summary>
    public static Func<string, bool> InsertsInto(string table) =>
        commandText => commandText.Contains("INSERT", StringComparison.Ordinal) && commandText.Contains($"[{table}]", StringComparison.Ordinal);

    /// <summary>
    /// A command with a delete in it that names the table: rows taken from there, by one statement or among the writes of one save.
    /// </summary>
    public static Func<string, bool> DeletesFrom(string table) =>
        commandText => commandText.Contains("DELETE", StringComparison.Ordinal) && commandText.Contains($"[{table}]", StringComparison.Ordinal);

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await RunAsync(command);

        return result;
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        await RunAsync(command);

        return result;
    }

    private async Task RunAsync(DbCommand command)
    {
        if (!isMatch(command.CommandText)) return;

        Matches++;

        if (Matches <= times) await work();
    }
}