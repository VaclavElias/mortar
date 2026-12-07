using System.Security.Claims;

namespace Mortar.Tests.Services;

public class MortarPrincipalTests
{
    [Fact]
    public void Create_CarriesMortarsUserId()
    {
        var user = new User { Id = 42, DisplayName = "Ada Lovelace", Email = "ada@example.com", AvatarUrl = "https://example.com/ada.png" };

        var principal = MortarPrincipal.Create(user);

        principal.Identity!.IsAuthenticated.Should().BeTrue();
        principal.GetUserId().Should().Be(42);
        principal.FindFirstValue(ClaimTypes.Name).Should().Be("Ada Lovelace");
        principal.FindFirstValue(ClaimTypes.Email).Should().Be("ada@example.com");
        principal.FindFirstValue(MortarPrincipal.AvatarClaimType).Should().Be("https://example.com/ada.png");
    }

    [Fact]
    public void Create_MarksOnlyTheUserItIsToldTo_AsReadOnly()
    {
        var user = new User { Id = 42, DisplayName = "Demo visitor", Email = "demo@mortar.invalid" };

        MortarPrincipal.Create(user).IsReadOnly().Should().BeFalse();
        MortarPrincipal.Create(user, isReadOnly: true).IsReadOnly().Should().BeTrue();
        MortarPrincipal.Create(user, isReadOnly: true).GetUserId().Should().Be(42);
    }

    [Fact]
    public void GetUserId_IsNullForAnAnonymousVisitor()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        principal.GetUserId().Should().BeNull();
    }
}