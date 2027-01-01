namespace Mortar.Core;

/// <summary>
/// One sprint of an external source with its work items, in the order of the source's backlog.
/// </summary>
public sealed record ExternalSprint(string Name, IReadOnlyList<ExternalItem> Items)
{
    public bool HasChildItems => Items.Any(item => item.ChildItems.Count > 0);
}