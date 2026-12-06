namespace Mortar.Domain;

/// <summary>
/// How an item on the cards page shows its labels.
/// </summary>
public enum CardLabelDisplay
{
    /// <summary>
    /// No labels on the cards.
    /// </summary>
    None,

    /// <summary>
    /// Badges with the names, on a second line under the title.
    /// </summary>
    Below,

    /// <summary>
    /// Badges with the names, on the title's line.
    /// </summary>
    Inline,

    /// <summary>
    /// A coloured dot per label after the title; the name shows as a tooltip.
    /// </summary>
    Dots
}