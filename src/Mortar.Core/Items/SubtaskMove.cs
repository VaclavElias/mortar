namespace Mortar.Core;

/// <summary>
/// How putting an item under another as its subtask ended (<c>SubtaskService.MoveUnderAsync</c>). An item of
/// its own that holds more than a subtask can is refused, and the outcome says what it holds, so nothing is
/// lost without a word.
/// </summary>
public enum SubtaskMove
{
    /// <summary>
    /// The item is under its new parent, or at its new place among the subtasks.
    /// </summary>
    Moved,

    /// <summary>
    /// It was there already, and nothing was written.
    /// </summary>
    Unchanged,

    /// <summary>
    /// Refused: the item has subtasks of its own, and a subtask has none.
    /// </summary>
    HasSubtasks,

    /// <summary>
    /// Refused: the item has notes, and a subtask has a title alone.
    /// </summary>
    HasNotes,

    /// <summary>
    /// Refused: the item has labels.
    /// </summary>
    HasLabels,

    /// <summary>
    /// Refused: the item is in several projects, and a subtask is where its parent is.
    /// </summary>
    InSeveralProjects,

    /// <summary>
    /// One of the two is gone, archived, not the user's to change or of another owner.
    /// </summary>
    Unavailable,

    /// <summary>
    /// The user is read only.
    /// </summary>
    ReadOnly
}