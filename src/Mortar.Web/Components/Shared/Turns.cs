namespace Mortar.Web.Components.Shared;

/// <summary>
/// Work done one piece at a time: each waits for the one before it, however that ended, so an older answer never
/// comes in over a newer one. It is for work whose every piece counts, as a save and the reload after it; where
/// only the last answer counts, <see cref="LatestRequest"/> is the one.
/// </summary>
public sealed class Turns
{
    private Task _last = Task.CompletedTask;

    /// <summary>
    /// Does the work once everything asked for before it is over.
    /// </summary>
    public Task RunAsync(Func<Task> work)
    {
        _last = RunAfterAsync(_last, work);

        return _last;
    }

    private static async Task RunAfterAsync(Task earlier, Func<Task> work)
    {
        // Completes when the earlier one has, without its error: whoever asked for that one hears of it.
        await Task.WhenAny(earlier);
        await work();
    }
}