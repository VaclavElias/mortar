namespace Mortar.Core;

/// <summary>
/// What came of a change to several items at once: how it ended as a whole, how many items were changed, and how
/// many were passed over because the change could not be made to them. An item that was as asked already counts
/// as neither.
/// </summary>
/// <param name="Outcome">
/// <see cref="ChangeOutcome.Saved"/> when any item was changed, <see cref="ChangeOutcome.Unavailable"/> when none
/// was and some were passed over, <see cref="ChangeOutcome.Unchanged"/> when every item was as asked already, and
/// <see cref="ChangeOutcome.ReadOnly"/> for a user who may only look.
/// </param>
/// <param name="Changed">The items that were changed and stored, or deleted where that was the change.</param>
/// <param name="PassedOver">
/// The items that are gone, that are not the user's to change, or to delete, which only the owner does, or that
/// the change does not fit, as a project of another owner than the item's.
/// </param>
public sealed record ItemsChangeResult(ChangeOutcome Outcome, int Changed = 0, int PassedOver = 0)
{
    /// <summary>
    /// The result of a change that was tried, from what it counted.
    /// </summary>
    public static ItemsChangeResult Of(int changed, int passedOver) =>
        new(changed > 0 ? ChangeOutcome.Saved : passedOver > 0 ? ChangeOutcome.Unavailable : ChangeOutcome.Unchanged, changed, passedOver);
}