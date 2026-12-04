using Microsoft.Extensions.DependencyInjection;
using Mortar.Services;

namespace Mortar.Tests.Services;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddMortarServices_ReturnsTheSameCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddMortarServices();

        result.Should().BeSameAs(services);
    }

    [Fact]
    public void AddMortarServices_ThrowsOnNull()
    {
        IServiceCollection services = null!;

        var act = () => services.AddMortarServices();

        act.Should().Throw<ArgumentNullException>();
    }
}