namespace Mortar.Domain;

/// <summary>
/// A user's star on an item. It is that user's own: nobody else sees it.
/// </summary>
public class ItemStar
{
    public int ItemId { get; set; }

    public Item? Item { get; set; }

    public int UserId { get; set; }

    public User? User { get; set; }
}