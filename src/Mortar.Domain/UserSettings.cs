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
    /// How many cards the cards page puts side by side: with every project, and in a view that has no layout
    /// of its own.
    /// </summary>
    public CardLayout CardLayout { get; set; }

    /// <summary>
    /// The views that have a layout of their own, each once; <c>null</c> while no view has one, as in the
    /// settings stored before there was such a thing. A view that was deleted may still be here: an id is not
    /// given again, so it is in nobody's way, and it goes when a layout is next chosen for a view.
    /// </summary>
    public List<ViewCardLayout>? ViewCardLayouts { get; set; }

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
    /// How many cards the cards page puts side by side in a view: the view's own layout where it has one,
    /// and otherwise, as with every project, <see cref="CardLayout"/>.
    /// </summary>
    public CardLayout CardLayoutOf(int? viewId) =>
        viewId is not null && ViewCardLayouts?.FirstOrDefault(own => own.ViewId == viewId) is { } layout ? layout.Layout : CardLayout;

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