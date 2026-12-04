using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mortar.Infrastructure;
using Mortar.Services;

namespace Mortar.Tests.Services;

public class ServiceCollectionExtensionsTests
{
    private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=Mortar_NotOpened;Trusted_Connection=True";

    [Fact]
    public void AddMortarServices_RegistersTheContextFactory()
    {
        var services = new ServiceCollection();

        services.AddMortarServices(ConnectionString);

        using var provider = services.BuildServiceProvider();
        provider.GetService<IDbContextFactory<MortarDbContext>>().Should().NotBeNull();
    }

    [Fact]
    public void AddMortarServices_ThrowsOnNullServices()
    {
        IServiceCollection services = null!;

        var act = () => services.AddMortarServices(ConnectionString);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void AddMortarServices_ThrowsOnAnEmptyConnectionString(string connectionString)
    {
        var services = new ServiceCollection();

        var act = () => services.AddMortarServices(connectionString);

        act.Should().Throw<ArgumentException>();
    }
}