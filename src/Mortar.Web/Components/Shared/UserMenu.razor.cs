using Microsoft.AspNetCore.Components.Authorization;

namespace Mortar.Web.Components.Shared;

/// <summary>
/// The signed-in user's menu: who they are, the colour of their main buttons, how close the rows are and sign out.
/// </summary>
public partial class UserMenu(UserSettingsService settingsService, NavigationManager navigation) : CancellableComponent
{
    private static readonly (Density Density, string Text)[] _densities =
    [
        (Density.Comfortable, "Comfortable"),
        (Density.Cosy, "Cosy"),
        (Density.Compact, "Compact"),
        (Density.Tight, "Tight")
    ];

    private Colour _primaryColour = UserSettings.DefaultPrimaryColour;
    private Density _density;

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationState { get; set; }

    [CascadingParameter(Name = ReadOnlyUser.CascadeName)]
    private bool IsReadOnly { get; set; }

    // The error page shows this layout to an anonymous visitor too, and nobody's settings can be read then.
    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationState is null || (await AuthenticationState).User.GetUserId() is null) return;

        var settings = await settingsService.GetAsync(DisposalToken);
        _primaryColour = settings.PrimaryColour ?? UserSettings.DefaultPrimaryColour;
        _density = settings.Density;
    }

    private async Task SetPrimaryColourAsync(Colour? colour)
    {
        await settingsService.SetPrimaryColourAsync(colour == UserSettings.DefaultPrimaryColour ? null : colour, DisposalToken);

        // Nothing was stored for a read-only user, and loading the page again would take the message that says so with it.
        if (IsReadOnly) return;

        // The colour's name sits on <html>, which is rendered outside the circuit: load the page again to take it.
        navigation.Refresh(forceReload: true);
    }

    private async Task SetDensityAsync(Density density)
    {
        await settingsService.SetDensityAsync(density, DisposalToken);

        if (IsReadOnly) return;

        // The density sits on <html> too.
        navigation.Refresh(forceReload: true);
    }
}