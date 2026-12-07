namespace Mortar.Domain;

/// <summary>
/// How many cards the cards page puts side by side as the window grows.
/// </summary>
public enum CardLayout
{
    /// <summary>
    /// Two, three, then four cards across on the widest screens.
    /// </summary>
    Standard,

    /// <summary>
    /// Wider cards: two, then three across on the widest screens.
    /// </summary>
    Wide,

    /// <summary>
    /// Narrower cards: three, four, then six across on the widest screens.
    /// </summary>
    Narrow,

    /// <summary>
    /// One more card across at every width: two, three, four, then six.
    /// </summary>
    Gradual
}