using Mortar.Web.Authentication;
using Mortar.Web.Components.Shared;

namespace Mortar.Web.Components.Pages;

/// <summary>
/// The signed-in user's account: who they are signed in as, and the danger zone, where they delete everything
/// they made or the account itself. Each is asked about first.
/// </summary>
public partial class Account(AccountService accountService, NavigationManager navigation) : CancellableComponent
{
    private const string CannotDelete = "The demo is read only: nothing can be deleted";

    private Deletion? _asking;
    private bool _isDataDeleted;

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    private void Ask(Deletion deletion)
    {
        _asking = deletion;
        _isDataDeleted = false;
    }

    private async Task DeleteDataAsync()
    {
        await accountService.DeleteDataAsync(DisposalToken);

        _asking = null;
        _isDataDeleted = true;
    }

    private async Task DeleteAccountAsync()
    {
        var isDeleted = await accountService.DeleteAccountAsync(DisposalToken);
        _asking = null;

        if (!isDeleted) return;

        // The page is loaded anew: the request finds no user behind the cookie, signs the browser out
        // and shows the welcome page.
        navigation.NavigateTo(AuthenticationExtensions.WelcomePath, forceLoad: true);
    }

    private enum Deletion
    {
        Data,
        Account
    }
}