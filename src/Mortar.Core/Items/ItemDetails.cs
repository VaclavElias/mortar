using System.Diagnostics.CodeAnalysis;

namespace Mortar.Core;

/// <summary>
/// An item as its dialog shows it: what a row shows of it (<see cref="ItemSummary"/>), when it was last changed,
/// done and archived, and who added it.
/// </summary>
public sealed record ItemDetails : ItemSummary
{
    /// <summary>
    /// Makes the details of an item from its summary, to which the rest is added.
    /// </summary>
    [SetsRequiredMembers]
    public ItemDetails(ItemSummary summary) : base(summary)
    {
    }

    public DateTime UpdatedAt { get; init; }

    /// <summary>
    /// When the item was marked done, or null while it is not.
    /// </summary>
    public DateTime? DoneAt { get; init; }

    /// <summary>
    /// When the item was archived, or null while it is not.
    /// </summary>
    public DateTime? ArchivedAt { get; init; }

    /// <summary>
    /// The name of who added the item, where that can be somebody other than the reader: on an item a member
    /// added, and on every item of a project that is shared with the reader. Null on an item of the reader's own
    /// that the reader added, which says only when.
    /// </summary>
    public string? AddedBy { get; init; }
}