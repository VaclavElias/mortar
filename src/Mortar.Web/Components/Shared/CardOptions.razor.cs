namespace Mortar.Web.Components.Shared;

/// <summary>
/// The choices of how the cards page looks, each stored through <see cref="UserSettingsService"/> as it is made.
/// The page binds to both (<c>@bind-Layout</c>, <c>@bind-Labels</c>) and asks <see cref="ColumnsOf"/> for a card's classes.
/// </summary>
public partial class CardOptions(UserSettingsService settingsService) : CancellableComponent
{
    // The column classes of each layout: Bootstrap's grid has twelve parts, so `col-3` is four cards across.
    // The widths are those of the window: md from 768px, lg from 1024px, xl from 1280px, 2xl from 1536px.
    private static readonly (CardLayout Layout, string Text, string Columns)[] _layouts =
    [
        (CardLayout.Wide, "Wide: 2, then 3 across", "col-12 lg:col-6 2xl:col-4"),
        (CardLayout.Standard, "Standard: 2, 3, then 4 across", "col-12 md:col-6 xl:col-4 2xl:col-3"),
        (CardLayout.Narrow, "Narrow: 3, 4, then 6 across", "col-12 md:col-4 xl:col-3 2xl:col-2"),
        (CardLayout.Gradual, "Gradual: 2, 3, 4, then 6 across", "col-12 md:col-6 lg:col-4 xl:col-3 2xl:col-2")
    ];

    private static readonly (CardLabelDisplay Display, string Text)[] _labelDisplays =
    [
        (CardLabelDisplay.None, "Hidden"),
        (CardLabelDisplay.Below, "Names, under the title"),
        (CardLabelDisplay.Inline, "Names, beside the title"),
        (CardLabelDisplay.Dots, "Coloured dots")
    ];

    [Parameter]
    public CardLayout Layout { get; set; }

    [Parameter]
    public EventCallback<CardLayout> LayoutChanged { get; set; }

    [Parameter]
    public CardLabelDisplay Labels { get; set; }

    [Parameter]
    public EventCallback<CardLabelDisplay> LabelsChanged { get; set; }

    /// <summary>
    /// The grid classes of one card's column in a layout.
    /// </summary>
    public static string ColumnsOf(CardLayout layout) => _layouts.First(option => option.Layout == layout).Columns;

    private async Task SetLayoutAsync(CardLayout layout)
    {
        await settingsService.SetCardLayoutAsync(layout, DisposalToken);
        await LayoutChanged.InvokeAsync(layout);
    }

    private async Task SetLabelsAsync(CardLabelDisplay display)
    {
        await settingsService.SetCardLabelsAsync(display, DisposalToken);
        await LabelsChanged.InvokeAsync(display);
    }
}