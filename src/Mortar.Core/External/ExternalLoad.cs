namespace Mortar.Core;

/// <summary>
/// What was read from an external source for a project the last time, as a page shows it: the sprints, when they
/// were read, and what went wrong at the last try. A try that fails keeps the sprints from before.
/// </summary>
public sealed record ExternalLoad(IReadOnlyList<ExternalSprint> Sprints, DateTime? LoadedAt, string? Error)
{
    /// <summary>
    /// Nothing was read yet, since the app started.
    /// </summary>
    public static ExternalLoad NotLoaded { get; } = new([], null, null);
}