namespace Mortar.Domain;

/// <summary>
/// What a user has chosen for themselves. Stored as one JSON object on the user's row.
/// </summary>
public class UserSettings
{
    /// <summary>
    /// The colour of the main buttons and of everything else that takes the primary colour; <c>null</c> is Mortar's own.
    /// </summary>
    public Colour? PrimaryColour { get; set; }

    /// <summary>
    /// How the cards page shows an item's labels.
    /// </summary>
    public CardLabelDisplay CardLabels { get; set; }
}