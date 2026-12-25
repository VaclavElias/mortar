namespace Mortar.Core;

/// <summary>
/// A project as the signed-in user sees it: what a page shows of it, and what that user is in it. It is read
/// for one user and never stored, so the role is always the reader's own.
/// </summary>
public sealed record ProjectSummary
{
    public required int Id { get; init; }

    public required int OwnerId { get; init; }

    public required string Name { get; init; }

    public bool IsInbox { get; init; }

    public Colour? Colour { get; init; }

    /// <summary>
    /// What the signed-in user is in the project.
    /// </summary>
    public ProjectRole Role { get; init; }

    /// <summary>
    /// Whether the user may add and change the project's items and labels.
    /// </summary>
    public bool CanEdit => Role >= ProjectRole.Editor;

    /// <summary>
    /// Whether the user may put the item in this project: an item stays among its owner's projects.
    /// </summary>
    public bool CanHold(ItemSummary item)
    {
        ArgumentNullException.ThrowIfNull(item);

        return CanEdit && OwnerId == item.OwnerId;
    }
}