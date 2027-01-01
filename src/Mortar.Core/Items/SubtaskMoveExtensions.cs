namespace Mortar.Core;

/// <summary>
/// What a refused <see cref="SubtaskMove"/> says to the user.
/// </summary>
public static class SubtaskMoveExtensions
{
    /// <summary>
    /// Why the item was not made a subtask, as a sentence, or null when it was not refused for what it holds.
    /// </summary>
    public static string? Refusal(this SubtaskMove move) => move switch
    {
        SubtaskMove.HasSubtasks => "It has subtasks of its own, and a subtask has none.",
        SubtaskMove.HasNotes => "It has notes, and a subtask has a title alone. Take the notes out first.",
        SubtaskMove.HasLabels => "It has labels, and a subtask has none. Take the labels off first.",
        SubtaskMove.InSeveralProjects => "It is in several projects, and a subtask is where its item is. Leave it in one first.",
        _ => null
    };

    /// <summary>
    /// What to tell the user after a move that was not made: the refusal, or that one of the two is not there.
    /// Nothing for a move that was made, one that changed nothing, and a read-only user, who is told elsewhere.
    /// </summary>
    public static string? WhyNot(this SubtaskMove move) =>
        move.Refusal() ?? (move == SubtaskMove.Unavailable ? "One of the two is gone, or you may no longer change it." : null);
}