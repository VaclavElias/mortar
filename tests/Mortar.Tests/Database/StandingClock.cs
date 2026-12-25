namespace Mortar.Tests.Database;

/// <summary>
/// A clock that stands still, for the services of a test (<see cref="DatabaseFixture.CreateServicesFor(User, TimeProvider, Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor?)"/>):
/// every change made with it has the same time, so a rule that told two writes apart by their time would fail.
/// </summary>
public sealed class StandingClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}