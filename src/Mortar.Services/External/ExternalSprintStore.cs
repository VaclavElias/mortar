using System.Collections.Concurrent;

namespace Mortar.Services;

/// <summary>
/// What was read from an external source, kept in the app's memory until it restarts: the trial has no table.
/// One for the app, and each reading is kept under the user it was read for, so nobody is handed another's.
/// </summary>
public sealed class ExternalSprintStore
{
    private readonly ConcurrentDictionary<(int UserId, int ProjectId), ExternalLoad> _loads = new();

    internal ExternalLoad Get(int userId, int projectId) => _loads.GetValueOrDefault((userId, projectId), ExternalLoad.NotLoaded);

    internal void Set(int userId, int projectId, ExternalLoad load) => _loads[(userId, projectId)] = load;
}