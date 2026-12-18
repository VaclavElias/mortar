namespace Mortar.Web.Components.Shared;

/// <summary>
/// How one of Mortar's colours is shown: the theme class that paints it and the name a person reads.
/// </summary>
public static class ColourExtensions
{
    /// <summary>
    /// The theme class for the colour. Leaf has one of its own, so it stays orange when the user's primary colour is another.
    /// </summary>
    public static string ThemeClass(this Colour colour) => colour switch
    {
        Colour.Leaf => "theme-leaf",
        Colour.Canopy => "theme-accent",
        Colour.Park => "theme-success",
        Colour.Ivy => "theme-danger",
        Colour.Plane => "theme-warning",
        Colour.Sky => "theme-info",
        Colour.Slate => "theme-slate",
        Colour.Brick => "theme-brick",
        _ => throw new ArgumentOutOfRangeException(nameof(colour), colour, "This colour has no theme class. Add one here and in Styles/custom.scss.")
    };

    public static string DisplayName(this Colour colour) => colour switch
    {
        Colour.Leaf => "Orange",
        Colour.Canopy => "Lime",
        Colour.Park => "Green",
        Colour.Ivy => "Red",
        Colour.Plane => "Gold",
        Colour.Sky => "Sky blue",
        Colour.Slate => "Slate",
        Colour.Brick => "Brick",
        _ => colour.ToString()
    };
}