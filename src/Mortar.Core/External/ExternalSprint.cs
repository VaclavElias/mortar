namespace Mortar.Core;

/// <summary>
/// One sprint of an external source with its work items, in the order of the source's backlog.
/// </summary>
public sealed record ExternalSprint(string Name, IReadOnlyList<ExternalItem> Items)
{
    public bool HasChildItems => Items.Any(item => item.ChildItems.Count > 0);

    /// <summary>
    /// The sprint as a list of Mortar's shows it: the open work items first and the done ones below, each group
    /// in the backlog's order. A story's tasks keep their order, which is often the order of the work.
    /// </summary>
    public ExternalSprint OpenFirst() => this with { Items = [.. Items.OrderBy(item => item.IsDone)] };
}