namespace Mortar.Core;

/// <summary>
/// Which arrangement of the cards is meant: that of a view, or of all the cards with no view, in a number of
/// columns. A window that shows another number of columns has another arrangement.
/// </summary>
public sealed record ArrangementKey(int? ViewId, int ColumnCount);