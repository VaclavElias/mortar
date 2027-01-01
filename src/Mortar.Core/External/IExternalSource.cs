namespace Mortar.Core;

/// <summary>
/// A system outside Mortar that holds work items in sprints. Azure DevOps is the first; its client is in
/// <c>Mortar.Infrastructure</c>.
/// </summary>
public interface IExternalSource
{
    /// <summary>
    /// The sprints of these names, each with its work items and their subtasks, in the order the names are given.
    /// </summary>
    /// <exception cref="ExternalSourceException">The source could not be read.</exception>
    Task<IReadOnlyList<ExternalSprint>> GetSprintsAsync(IReadOnlyList<string> sprints, CancellationToken token);
}