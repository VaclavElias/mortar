namespace Mortar.Domain;

/// <summary>
/// What a user has chosen for themselves. Stored as one JSON object on the user's row.
/// </summary>
public class UserSettings
{
    /// <summary>
    /// Mortar's own main colour, which the primary role of <c>Styles/custom.scss</c> follows too.
    /// </summary>
    public static Colour DefaultPrimaryColour => Colour.Sky;

    /// <summary>
    /// The colour of the main buttons and of everything else that takes the primary colour; <c>null</c> is Mortar's own.
    /// </summary>
    public Colour? PrimaryColour { get; set; }

    /// <summary>
    /// How the cards page shows an item's labels.
    /// </summary>
    public CardLabelDisplay CardLabels { get; set; }

    /// <summary>
    /// How many cards the cards page puts side by side.
    /// </summary>
    public CardLayout CardLayout { get; set; }

    /// <summary>
    /// The view the cards page showed last, which it opens again; <c>null</c> is every project.
    /// </summary>
    public int? CardsViewId { get; set; }

    /// <summary>
    /// How much room the rows of every list and card take.
    /// </summary>
    public Density Density { get; set; }

    public Season Season { get; set; }

    public bool ReduceMotion { get; set; }

    /// <summary>
    /// A site can turn the artwork off altogether. Otherwise a personal choice comes first, then the site's
    /// default. Automatic follows the northern seasons, with the first snow on the autumn trees in winter.
    /// </summary>
    public Season SeasonOn(DateTimeOffset date, Season siteSeason)
    {
        if (siteSeason == Season.None) return Season.None;

        if (Season != Season.Automatic) return Season;

        if (siteSeason != Season.Automatic) return siteSeason;

        return date.Month switch
        {
            >= 3 and <= 5 => Season.Spring,
            >= 6 and <= 8 => Season.Summer,
            >= 9 and <= 11 => Season.Autumn,
            _ => Season.FirstSnow
        };
    }
}