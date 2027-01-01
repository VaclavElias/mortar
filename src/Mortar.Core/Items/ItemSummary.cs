namespace Mortar.Core;

/// <summary>
/// An item as a row of a list shows it, read for the signed-in user: with that user's star, whether that user may
/// change it, and its projects and labels as far as that user sees them. It is read for one user and never stored.
/// </summary>
public record ItemSummary
{
    public required int Id { get; init; }

    /// <summary>
    /// The owner of every project that holds the item: only a project of that owner's can take it
    /// (<see cref="ProjectSummary.CanHold"/>).
    /// </summary>
    public required int OwnerId { get; init; }

    public required string Title { get; init; }

    /// <summary>
    /// The notes, as Markdown.
    /// </summary>
    public string Body { get; init; } = "";

    /// <summary>
    /// Whether the item is done. A list changes this answer in place after a tick, so it is kept as it is said;
    /// when the item was done is the dialog's to know (<see cref="ItemDetails.DoneAt"/>).
    /// </summary>
    public bool IsDone { get; init; }

    /// <summary>
    /// When the item was archived, or null while it is not. A row of the archive says the day.
    /// </summary>
    public DateTime? ArchivedAt { get; init; }

    public bool IsArchived => ArchivedAt is not null;

    /// <summary>
    /// Whether the signed-in user starred the item. A star is each user's own, and nobody sees another's.
    /// </summary>
    public bool IsStarred { get; init; }

    /// <summary>
    /// Whether the signed-in user may change the item itself, its text, its tick and its place in the archive:
    /// its owner may, and an editor of any project that holds it. What the user may do in one project is that
    /// project's to say (<see cref="ProjectSummary.CanEdit"/>).
    /// </summary>
    public bool CanChange { get; init; }

    /// <summary>
    /// Whether the signed-in user may delete the item for good: its owner alone. An editor of a project that
    /// holds it archives it, which can be undone.
    /// </summary>
    public bool CanDelete { get; init; }

    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// The item's subtasks, in their order. Whoever may change the item may change them.
    /// </summary>
    public IReadOnlyList<Subtask> Subtasks { get; init; } = [];

    /// <summary>
    /// How many of the subtasks are done, for the count the item shows beside its title.
    /// </summary>
    public int DoneSubtasks => Subtasks.Count(subtask => subtask.IsDone);

    /// <summary>
    /// The projects that hold the item, those the user sees, each with the user's role in it.
    /// </summary>
    public IReadOnlyList<ProjectSummary> Projects { get; init; } = [];

    /// <summary>
    /// The labels on the item, those of the projects the user sees, by name.
    /// </summary>
    public IReadOnlyList<ItemLabel> Labels { get; init; } = [];
}