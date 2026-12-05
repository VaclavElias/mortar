namespace Mortar.Web.Seasons;

/// <summary>
/// The <c>Season</c> section of configuration: which seasonal look is on.
/// </summary>
public sealed class SeasonOptions
{
    public const string SectionName = "Season";

    public Season Current { get; set; }
}