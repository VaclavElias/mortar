using Microsoft.AspNetCore.Components.Authorization;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// The signed-in user's menu: who they are, the colour of their main buttons and sign out.
/// </summary>
public partial class UserMenu(UserSettingsService settingsService, NavigationManager navigation) : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    private Colour _primaryColour = Colour.Leaf;

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationState { get; set; }

    // The error page shows this layout to an anonymous visitor too, and nobody's settings can be read then.
    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationState is null || (await AuthenticationState).User.GetUserId() is null) return;

        var settings = await settingsService.GetAsync(_disposal.Token);
        _primaryColour = settings.PrimaryColour ?? Colour.Leaf;
    }

    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }

    private async Task SetPrimaryColourAsync(Colour? colour)
    {
        await settingsService.SetPrimaryColourAsync(colour is Colour.Leaf ? null : colour, _disposal.Token);

        // The colour's name sits on <html>, which is rendered outside the circuit: load the page again to take it.
        navigation.Refresh(forceReload: true);
    }
}