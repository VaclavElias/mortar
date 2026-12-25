namespace Mortar.Services;

/// <summary>
/// How a change the user asked for ended, where the user must be told.
/// </summary>
public enum ChangeOutcome
{
    /// <summary>
    /// The change is stored.
    /// </summary>
    Saved,

    /// <summary>
    /// Nothing was written: what was asked for is stored already, or the item changed under every attempt
    /// and the change can be asked for again.
    /// </summary>
    Unchanged,

    /// <summary>
    /// Somebody else changed the same text meanwhile. It was not overwritten, and the user chooses.
    /// </summary>
    Conflict,

    /// <summary>
    /// The item is gone, or the user may not change it any more. Which of the two is not said.
    /// </summary>
    Unavailable,

    /// <summary>
    /// The user may only look, as the demo's user.
    /// </summary>
    ReadOnly
}