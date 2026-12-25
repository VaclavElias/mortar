using Microsoft.JSInterop;
using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// Who a project is shared with. Its owner makes and takes back invitations, changes a member's role and takes
/// a member out; a member sees who is in the project and can leave it.
/// </summary>
public partial class Members(SharingService sharingService, CurrentUser currentUser, NavigationManager navigation, IJSRuntime js) : CancellableComponent
{
    private static readonly ProjectRole[] _memberRoles = [ProjectRole.Editor, ProjectRole.Viewer];

    private ProjectSharing? _sharing;
    private bool _isMissing;
    private int _userId;
    private int? _removingId;
    private bool _isLeaving;
    private string? _link;
    private ProjectRole _linkRole;
    private bool _isCopied;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    [Parameter]
    public int ProjectId { get; set; }

    // The page instance is reused when the address changes from one project to another, and a link belongs to one.
    protected override async Task OnParametersSetAsync()
    {
        if (_sharing?.Project.Id == ProjectId) return;

        _link = null;
        _removingId = null;
        _isLeaving = false;
        _userId = await currentUser.GetIdAsync();

        await ReloadAsync();
    }

    private static string RoleName(ProjectRole role) => role == ProjectRole.Editor ? "Editor" : "Viewer";

    private static string RoleWithArticle(ProjectRole role) => role == ProjectRole.Editor ? "an editor" : "a viewer";

    private static string RoleMeaning(ProjectRole role) => role == ProjectRole.Editor ? "adds and changes items and labels" : "only looks";

    private async Task ReloadAsync()
    {
        _sharing = await sharingService.GetSharingAsync(ProjectId, DisposalToken);
        _isMissing = _sharing is null;
    }

    // The link carries the token, which is not stored: the page shows it until it is left.
    private async Task InviteAsync(ProjectRole role)
    {
        var token = await sharingService.InviteAsync(ProjectId, role);

        _link = navigation.ToAbsoluteUri($"invitations/{token}").ToString();
        _linkRole = role;
        _isCopied = false;

        await ReloadAsync();
    }

    // The browser's own function is called by name, so there is no script file; where a browser refuses,
    // the link is still in the box to be copied by hand.
    private async Task CopyAsync()
    {
        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", DisposalToken, _link);
            _isCopied = true;
        }
        catch (Exception exception) when (exception is JSDisconnectedException or JSException or OperationCanceledException)
        {
            _isCopied = false;
        }
    }

    // The link on the page may be the one taken back, and which it is cannot be told: the token is not stored.
    private async Task RevokeAsync(ProjectInvitation invitation)
    {
        await sharingService.RevokeAsync(invitation.Id);

        _link = null;

        await ReloadAsync();
    }

    private async Task SetRoleAsync(ProjectMember member, ProjectRole role)
    {
        await sharingService.SetRoleAsync(ProjectId, member.UserId, role);
        await ReloadAsync();
    }

    private async Task RemoveAsync(ProjectMember member)
    {
        await sharingService.RemoveAsync(ProjectId, member.UserId);

        _removingId = null;

        await ReloadAsync();
    }

    // Nothing was stored for a read-only user, who stays on the page, and whoever went to another page stays there.
    private async Task LeaveAsync()
    {
        await sharingService.LeaveAsync(ProjectId);

        _isLeaving = false;

        if (!IsReadOnly && !DisposalToken.IsCancellationRequested) navigation.NavigateTo("inbox");
    }
}