using Microsoft.JSInterop;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// Puts a text on the clipboard, one for the circuit. The browser's own function is called by name, so there is
/// no script file; a browser may refuse, as one does that was not just clicked in. <see cref="CopyButton"/> says
/// in its own label how a copy ended. A copy that has no button, as of an item whose title is clicked with Ctrl
/// held, is announced, and <see cref="CopiedLine"/> says so in the shell.
/// </summary>
public sealed class Clipboard(IJSRuntime js)
{
    /// <summary>
    /// Raised when a copy that is announced ended: whether the browser took the text. It comes from the code
    /// that copied, so a component goes back through its renderer before it draws.
    /// </summary>
    public event Action<bool>? Announced;

    /// <summary>
    /// Copies the text: true when the browser took it, false when it refused, and nothing when the browser is gone.
    /// </summary>
    public async Task<bool?> CopyAsync(string text, CancellationToken token = default)
    {
        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", token, text);

            return true;
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
        catch (JSException)
        {
            return false;
        }
    }

    /// <summary>
    /// Copies the text and announces how that ended.
    /// </summary>
    public async Task CopyAndAnnounceAsync(string text, CancellationToken token = default)
    {
        if (await CopyAsync(text, token) is { } isCopied) Announced?.Invoke(isCopied);
    }
}