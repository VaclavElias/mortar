using Microsoft.Extensions.DependencyInjection;

namespace Mortar.Services;

/// <summary>
/// Registers Mortar's services with the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds every Mortar service. The web project calls this once from <c>Program.cs</c>.
    /// </summary>
    public static IServiceCollection AddMortarServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }
}