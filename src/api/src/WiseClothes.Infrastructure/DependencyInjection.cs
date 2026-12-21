using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>Composition-root registrations for Infrastructure adapters.</summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers the DbContext (Postgres by default, Sqlite for tests),
    /// storage, auth, AI, weather, application services, and optionally the
    /// scan-processing hosted service.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="connectionString">Database connection string.</param>
    /// <param name="databaseProvider">Npgsql (default) or Sqlite.</param>
    /// <param name="storageRoot">Local object-storage root path.</param>
    /// <param name="jwtSigningKey">JWT HMAC secret.</param>
    /// <param name="jwtIssuer">JWT issuer.</param>
    /// <param name="jwtAudience">JWT audience.</param>
    /// <param name="registerScanHostedService">Whether to host scan polling in this process.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddWiseClothesInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string? databaseProvider,
        string storageRoot,
        string jwtSigningKey,
        string jwtIssuer,
        string jwtAudience,
        bool registerScanHostedService)
    {
        bool useSqlite = string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase);
        services.AddDbContext<WiseClothesDbContext>(options =>
        {
            if (useSqlite)
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseNpgsql(connectionString);
            }
        });
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<WiseClothesDbContext>());

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IJwtTokenService>(new HmacJwtTokenService(jwtSigningKey, jwtIssuer, jwtAudience));
        services.AddSingleton<IObjectStorage>(new LocalObjectStorage(storageRoot));
        services.AddScoped<IAiTaggingService, HeuristicAiTaggingService>();

        services.AddHttpClient<IWeatherProvider, OpenMeteoWeatherProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("WiseClothes/0.1 (+https://api.open-meteo.com)");
        });

        services.AddScoped<MeterService>();
        services.AddScoped<WeatherService>();
        services.AddScoped<ClosetService>();
        services.AddScoped<ScanService>();
        services.AddScoped<ScanProcessingService>();
        services.AddScoped<IOutfitGenerator, RuleOutfitGenerator>();
        services.AddScoped<OutfitService>();
        services.AddScoped<CalendarService>();
        services.AddScoped<CommunityService>();

        if (registerScanHostedService)
        {
            services.AddHostedService<ScanProcessingHostedService>();
        }

        return services;
    }
}
