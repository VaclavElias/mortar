using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// Copies a text to the clipboard. The browser's own function is called by name, so there is no script file;
/// a browser may refuse, and the button says so for a moment.
/// </summary>
public partial class CopyButton(IJSRuntime js) : CancellableComponent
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
        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", DisposalToken, Text);
            _isCopied = true;
        }
        catch (JSDisconnectedException)
        {
            return;
        }
        catch (JSException)
        {
            _isCopied = false;
        }

        StateHasChanged();
        await Task.Delay(_resultShownFor, DisposalToken);

        _isCopied = null;
    }
}