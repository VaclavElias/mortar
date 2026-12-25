namespace Mortar.Services;

/// <summary>
/// How a tick ended, and whether the item is done as it is stored now. A page takes it in by the item's id, on
/// every place it shows the item, so the same answer taken in twice changes nothing.
/// </summary>
/// <param name="Outcome">How the tick ended.</param>
/// <param name="ItemId">The item that was ticked.</param>
/// <param name="IsDone">
/// What is stored, after <see cref="ChangeOutcome.Saved"/> and <see cref="ChangeOutcome.Unchanged"/>. Nothing is
/// said of an item that is gone or not the user's to change, nor to a read-only user.
/// </param>
public sealed record ItemDoneResult(ChangeOutcome Outcome, int ItemId, bool? IsDone = null);