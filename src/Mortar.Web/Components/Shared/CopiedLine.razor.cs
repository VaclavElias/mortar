namespace Mortar.Web.Components.Shared;

/// <summary>
/// Says how a copy ended that no button reports, whenever <see cref="Clipboard"/> announces one.
/// </summary>
public partial class CopiedLine(Clipboard clipboard) : CancellableComponent
{
    private static readonly TimeSpan _shownFor = TimeSpan.FromSeconds(2);

    private bool? _isCopied;
    private int _copyCount;

    protected override void OnInitialized() => clipboard.Announced += OnAnnounced;

    protected override void Dispose(bool isDisposing)
    {
        if (isDisposing)
        {
            clipboard.Announced -= OnAnnounced;
        }

        base.Dispose(isDisposing);
    }

    private void OnAnnounced(bool isCopied) => _ = InvokeAsync(() => ShowAsync(isCopied));

    // A second copy while the line shows keeps it for its own two seconds: only the latest one takes it away.
    private async Task ShowAsync(bool isCopied)
    {
        var copy = ++_copyCount;

        _isCopied = isCopied;
        StateHasChanged();

        try
        {
            await Task.Delay(_shownFor, DisposalToken);
        }
        catch (OperationCanceledException)
        {
            // The page is gone, and the line with it.
            return;
        }

        if (copy != _copyCount) return;

        _isCopied = null;
        StateHasChanged();
    }
}