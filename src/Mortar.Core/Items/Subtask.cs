namespace Mortar.Core;

/// <summary>
/// A subtask as it is shown under its item: a title and whether it is done, and nothing else. It is an item
/// with a parent, so its id is an item's: it is ticked and renamed as an item is.
/// </summary>
public sealed record Subtask(int Id, string Title, bool IsDone);