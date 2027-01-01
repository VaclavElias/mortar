namespace Mortar.Web.Components.Shared;

/// <summary>
/// The classes of a row of items, in one place: a row of a list and an item of a card are the same soft block,
/// and a subtask is that block a step further in. Whoever draws a row adds its own gap, its end padding and its
/// background, which differ. The two names a density is given through, <c>item-row</c> and <c>card-item</c>, are
/// in <c>wwwroot/app.css</c>.
/// </summary>
internal static class RowLook
{
    internal const string ListRows = "item-rows list-unstyled vstack gap-2 mb-0";
    internal const string CardRows = "card-items list-unstyled vstack gap-2 mb-0";
    internal const string ListRow = "item-row d-flex align-items-start md:align-items-center gap-3 ps-3 py-1 rounded-3";
    internal const string CardRow = "card-item d-flex align-items-start md:align-items-center ps-3 py-1 rounded-3";
    internal const string ListStep = "ms-9 md:ms-12";
    internal const string CardStep = "ms-6";
}