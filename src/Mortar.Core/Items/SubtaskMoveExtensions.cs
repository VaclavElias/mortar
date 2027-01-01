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
}