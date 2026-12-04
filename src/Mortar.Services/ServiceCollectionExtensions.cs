using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mortar.Infrastructure;

namespace Mortar.Services;

/// <summary>
/// Registers Mortar's services with the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds every Mortar service and the database context factory they use. The web project calls this once from <c>Program.cs</c>.
    /// </summary>
    public static IServiceCollection AddMortarServices(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContextFactory<MortarDbContext>(options => options.UseSqlServer(connectionString));

        return services;
    }
}