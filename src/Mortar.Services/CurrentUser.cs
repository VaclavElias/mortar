using Microsoft.AspNetCore.Components.Authorization;

namespace Mortar.Services;

/// <summary>
/// Gives the services the id of the user who owns the current circuit or request.
/// </summary>
public class CurrentUser(AuthenticationStateProvider authenticationStateProvider)
{
    /// <summary>
    /// Returns the signed-in user's id. Every query filters on it; there is no query without an owner.
    /// </summary>
    public async Task<int> GetIdAsync()
    {
        // The state is read on every call and never kept, so there is nothing to refresh when it changes.
#pragma warning disable BL0013
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013

        return state.User.GetUserId()
            ?? throw new InvalidOperationException("Nobody is signed in. A page that uses the user's data must require a signed-in user.");
    }
}