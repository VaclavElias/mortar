using Microsoft.AspNetCore.Components.Authorization;

namespace Mortar.Tests.Database;

/// <summary>
/// Stands in for the circuit's authentication state in a test: the given user is the one signed in,
/// read only when the test says so, as the demo's user is.
/// </summary>
public sealed class SignedInUser(User user, bool isReadOnly = false) : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(new AuthenticationState(MortarPrincipal.Create(user, isReadOnly)));
}