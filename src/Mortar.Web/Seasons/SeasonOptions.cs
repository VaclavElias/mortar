namespace Mortar.Web.Seasons;

/// <summary>
/// The <c>Season</c> section of configuration: which seasonal look is on, and how lively it is.
/// </summary>
public sealed class SeasonOptions
{
    public const string SectionName = "Season";

    public Season Current { get; set; }

    /// <summary>
    /// How many leaves, or whatever the season has, the wind carries across the scene behind a page; 0 for none.
    /// </summary>
    public int DriftingLeaves { get; set; } = 10;
}