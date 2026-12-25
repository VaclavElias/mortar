using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Mortar.Tests.Database;

/// <summary>
/// Runs a piece of work just before a matching command is sent to the database. A test gives it the write of one
/// change and, as the work, a second change made through other services: the second is then stored after the first
/// has read and before it writes, which two tasks started together would do only by chance.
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