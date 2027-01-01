namespace Mortar.Core;

/// <summary>
/// A work item as an external source holds it, a user story of Azure DevOps or one of its tasks: read there and
/// shown, never stored and never changed here. It has no id of Mortar's, so it is no <see cref="ItemSummary"/>
/// and nothing that acts on an item takes it.
/// </summary>
public sealed record ExternalItem
{
    /// <summary>
    /// The number the source gave it.
    /// </summary>
    public required int Id { get; init; }

    public required string Title { get; init; }

    /// <summary>
    /// The state in the source's own words, such as "Active".
    /// </summary>
    public required string State { get; init; }

    /// <summary>
    /// The name of whoever it is assigned to, or null when nobody is.
    /// </summary>
    public string? AssignedTo { get; init; }

    /// <summary>
    /// Where the source shows it, for a browser.
    /// </summary>
    public required string Address { get; init; }

    /// <summary>
    /// Its subtasks, in the source's order. A subtask has none of its own.
    /// </summary>
    public IReadOnlyList<ExternalItem> ChildItems { get; init; } = [];

    public ExternalStage Stage => StageOf(State);

    public bool IsDone => Stage == ExternalStage.Done;

    public int DoneChildItems => ChildItems.Count(child => child.IsDone);

    /// <summary>
    /// The step a state stands for. The names are those of Azure DevOps's processes; a state that is none of
    /// them is one somebody is working in.
    /// </summary>
    public static ExternalStage StageOf(string state)
    {
        ArgumentNullException.ThrowIfNull(state);

        return state.Trim().ToUpperInvariant() switch
        {
            "NEW" or "TO DO" or "PROPOSED" or "" => ExternalStage.New,
            "CLOSED" or "DONE" or "COMPLETED" or "REMOVED" => ExternalStage.Done,
            _ => ExternalStage.Active
        };
    }
}