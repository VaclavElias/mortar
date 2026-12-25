namespace Mortar.Domain;

/// <summary>
/// A label on an item in one of the item's projects. The database holds it to the placement and to the
/// project's own labels, so no label is on an item outside the label's project.
/// </summary>
public class ItemProjectLabel
{
    public int ItemId { get; set; }

    public int ProjectId { get; set; }

    public ItemProject? Placement { get; set; }

    public int LabelId { get; set; }

    public Label? Label { get; set; }
}