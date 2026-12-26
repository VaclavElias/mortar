namespace Mortar.Web.Components.Shared;

/// <summary>
/// Copies a text to the clipboard, through <see cref="Clipboard"/>. A browser may refuse, and the button says so
/// for a moment.
/// </summary>
public partial class CopyButton(Clipboard clipboard) : CancellableComponent
{
    private static readonly TimeSpan _resultShownFor = TimeSpan.FromSeconds(2);

    private bool? _isCopied;

    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>
    /// What the button says while it has nothing to report.
    /// </summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = "";

    [Parameter]
    public string Class { get; set; } = "btn-outline theme-secondary btn-sm";

    /// <summary>
    /// Whether the label has the copy icon before it, which turns into a tick once the text is copied.
    /// </summary>
    [Parameter]
    public bool HasIcon { get; set; }

    [Parameter]
    public string? Title { get; set; }

    private string Caption => _isCopied switch
    {
        true => "Copied",
        false => "Could not copy",
        null => Label
    };

    private async Task CopyAsync()
    {
        if (await clipboard.CopyAsync(Text, DisposalToken) is not { } isCopied) return;

        _isCopied = isCopied;
        StateHasChanged();
        await Task.Delay(_resultShownFor, DisposalToken);

        _isCopied = null;
    }
}