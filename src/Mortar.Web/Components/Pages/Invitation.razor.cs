using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// Where an invitation's link leads: it says who shares which project and as what, and the visitor accepts.
/// Opening the link alone changes nothing, so a preview of it in a chat does not use it up.
/// </summary>
public partial class Invitation(SharingService sharingService, NavigationManager navigation) : CancellableComponent
{
    private InvitationPreview? _preview;
    private bool _isLoaded;
    private bool _isAccepting;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    /// <summary>
    /// The secret part of the link.
    /// </summary>
    [Parameter]
    public string? Token { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        _preview = await sharingService.GetInvitationAsync(Token, DisposalToken);
        _isLoaded = true;
    }

    // A second click while the first is being stored accepts nothing more. An invitation that stopped working
    // in the meantime shows as one that does not work, and whoever went to another page stays there.
    private async Task AcceptAsync()
    {
        if (_isAccepting || Token is null) return;

        _isAccepting = true;

        var acceptedProjectId = await sharingService.AcceptAsync(Token);

        if (DisposalToken.IsCancellationRequested) return;

        if (acceptedProjectId is { } projectId)
        {
            navigation.NavigateTo($"projects/{projectId}");
            return;
        }

        _preview = await sharingService.GetInvitationAsync(Token, DisposalToken);
        _isAccepting = false;
    }
}