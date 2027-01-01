using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Mortar.Infrastructure.AzureDevOps;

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

        // The keys behind the sign-in cookie live in the database, so a restart signs nobody out.
        services.AddDataProtection()
            .SetApplicationName("Mortar")
            .PersistKeysToDbContext<MortarDbContext>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ChangeRelay>();
        services.AddOptions<DemoOptions>();
        services.AddOptions<AzureDevOpsOptions>();
        services.AddHttpClient<IExternalSource, AzureDevOpsClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddSingleton<ExternalSprintStore>();
        services.AddScoped<ChangeNotifier>();
        services.AddScoped<AccountService>();
        services.AddScoped<BoardQueries>();
        services.AddScoped<CardArrangementService>();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ItemTransferService>();
        services.AddScoped<DemoService>();
        services.AddScoped<ExternalSprintQueries>();
        services.AddScoped<SubtaskService>();
        services.AddScoped<ItemPlacementService>();
        services.AddScoped<ItemQueries>();
        services.AddScoped<ItemService>();
        services.AddScoped<LabelService>();
        services.AddScoped<ProjectService>();
        services.AddScoped<SharingService>();
        services.AddScoped<UserService>();
        services.AddScoped<UserSettingsService>();
        services.AddScoped<ViewService>();

        return services;
    }
}