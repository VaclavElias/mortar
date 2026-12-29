namespace Mortar.Web.Components.Shared;

/// <summary>
/// The choices of how the cards page looks, each stored through <see cref="UserSettingsService"/> as it is made.
/// The page binds to both (<c>@bind-Layout</c>, <c>@bind-Labels</c>); <see cref="CardColumns"/> turns a layout into
/// a number of columns. It also resets the arrangement the page shows, through <see cref="CardArrangementService"/>,
/// and the page hears of that from <see cref="ChangeNotifier"/>.
/// </summary>
public partial class CardOptions(UserSettingsService settingsService, CardArrangementService arrangementService) : CancellableComponent
{
    // The layouts in the order of the menu; how many cards each puts side by side is in CardColumns.
    private static readonly (CardLayout Layout, string Text)[] _layouts =
    [
        (CardLayout.Wide, "Wide: 2, then 3 across"),
        (CardLayout.Standard, "Standard: 2, 3, then 4 across"),
        (CardLayout.Narrow, "Narrow: 3, 4, then 6 across"),
        (CardLayout.Gradual, "Gradual: 2, 3, 4, then 6 across")
    ];

    // Each with an icon that draws a card's row the way the choice shows it.
    private static readonly (CardLabelDisplay Display, IconName Icon, string Text)[] _labelDisplays =
    [
        (CardLabelDisplay.None, IconName.LabelsHidden, "Hidden"),
        (CardLabelDisplay.Below, IconName.LabelsBelow, "Names, under the title"),
        (CardLabelDisplay.Inline, IconName.LabelsInline, "Names, beside the title"),
        (CardLabelDisplay.Dots, IconName.LabelsDots, "Coloured dots")
    ];

    /// <summary>
    /// The view the page shows, whose own layout is chosen here; without one, the layout of every project,
    /// which a view with none of its own follows.
    /// </summary>
    [Parameter]
    public int? ViewId { get; set; }

    [Parameter]
    public CardLayout Layout { get; set; }

    [Parameter]
    public EventCallback<CardLayout> LayoutChanged { get; set; }

    [Parameter]
    public CardLabelDisplay Labels { get; set; }

    [Parameter]
    public EventCallback<CardLabelDisplay> LabelsChanged { get; set; }

    /// <summary>
    /// The arrangement the page shows, once the window's width is known, and whether the user moved a card in it:
    /// only then is there something to reset.
    /// </summary>
    [Parameter]
    public ArrangementKey? Arrangement { get; set; }

    [Parameter]
    public bool IsArranged { get; set; }

    private async Task ResetAsync()
    {
        if (Arrangement is null) return;

        await arrangementService.ResetAsync(Arrangement);
    }

    private async Task SetLayoutAsync(CardLayout layout)
    {
        if (ViewId is { } viewId)
        {
            await settingsService.SetViewCardLayoutAsync(viewId, layout);
        }
        else
        {
            await settingsService.SetCardLayoutAsync(layout);
        }

        await LayoutChanged.InvokeAsync(layout);
    }

    private async Task SetLabelsAsync(CardLabelDisplay display)
    {
        await settingsService.SetCardLabelsAsync(display);
        await LabelsChanged.InvokeAsync(display);
    }
}