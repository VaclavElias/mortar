namespace Mortar.Services;

/// <summary>
/// What came of saving an item's title and notes: how it ended, and the two texts as they are stored afterwards.
/// The texts are null when the item was not read, for <see cref="ChangeOutcome.Unavailable"/> and
/// <see cref="ChangeOutcome.ReadOnly"/>: a user without access is not told what is stored.
/// </summary>
public sealed record ItemTextResult(ChangeOutcome Outcome, string? Title = null, string? Body = null);