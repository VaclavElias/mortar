namespace Mortar.Web.Components.Shared;

/// <summary>
/// Where <see cref="SubtaskRows"/> stand, which decides how a row looks and what it has room for.
/// </summary>
public enum SubtaskPlace
{
    /// <summary>
    /// Under a row of a list, in under its title.
    /// </summary>
    List,

    /// <summary>
    /// Under an item of a card, a step in, with one button for want of room.
    /// </summary>
    Card,

    /// <summary>
    /// In the item's dialog, under a heading of their own.
    /// </summary>
    Dialog
}