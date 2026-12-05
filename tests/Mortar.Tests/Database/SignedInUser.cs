using Microsoft.AspNetCore.Components.Authorization;
using Mortar.Domain;
using Mortar.Services;

namespace Mortar.Tests.Database;

/// <summary>
/// Stands in for the circuit's authentication state in a test: the given user is the one signed in.
/// </summary>
public sealed class SignedInUser(User user) : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(new AuthenticationState(MortarPrincipal.Create(user)));
}