namespace Mortar.Domain;

/// <summary>
/// How many cards the cards page puts side by side in one view, where the user chose that for the view: a
/// part of <see cref="UserSettings"/>, with the view by its id.
/// </summary>
public class ViewCardLayout
{
    public int ViewId { get; set; }

    public CardLayout Layout { get; set; }
}