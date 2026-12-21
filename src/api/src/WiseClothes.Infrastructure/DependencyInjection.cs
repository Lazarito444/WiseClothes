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
    /// <param name="storageProvider">Local (default) or AzureBlob.</param>
    /// <param name="azureConnectionString">Azure Blob connection string (AzureBlob only).</param>
    /// <param name="azureContainerName">Azure Blob container name.</param>
    /// <param name="stripeSecretKey">Stripe secret key (billing disabled when empty).</param>
    /// <param name="stripeWebhookSecret">Stripe webhook signing secret.</param>
    /// <param name="stripePriceId">Stripe Premium subscription price id.</param>
    /// <param name="emailSettings">Transactional email configuration (dev logging default).</param>
    /// <param name="aiSettings">AI provider configuration (heuristic default; Ollama for local models).</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddWiseClothesInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string? databaseProvider,
        string storageRoot,
        string jwtSigningKey,
        string jwtIssuer,
        string jwtAudience,
        bool registerScanHostedService,
        string? storageProvider = null,
        string? azureConnectionString = null,
        string? azureContainerName = null,
        string? stripeSecretKey = null,
        string? stripeWebhookSecret = null,
        string? stripePriceId = null,
        EmailSettings? emailSettings = null,
        AiSettings? aiSettings = null)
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
        if (string.Equals(storageProvider, "AzureBlob", StringComparison.OrdinalIgnoreCase)
            || string.Equals(storageProvider, "Azure", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IObjectStorage>(
                new AzureBlobObjectStorage(azureConnectionString ?? string.Empty, azureContainerName ?? "wiseclothes"));
        }
        else
        {
            services.AddSingleton<IObjectStorage>(new LocalObjectStorage(storageRoot));
        }

        services.AddSingleton<IBillingProvider>(
            new StripeBillingProvider(stripeSecretKey ?? string.Empty, stripeWebhookSecret ?? string.Empty, stripePriceId ?? string.Empty));
        EmailSettings email = emailSettings ?? new EmailSettings("Log", "no-reply@wiseclothes.local", "WiseClothes");
        if (string.Equals(email.Provider, "Smtp", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IEmailSender>(new SmtpEmailSender(email));
        }
        else
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }

        services.AddSingleton<IPushSender, LoggingPushSender>();
        AiSettings ai = aiSettings ?? new AiSettings();
        services.AddScoped<HeuristicAiTaggingService>();
        services.AddScoped<RuleOutfitGenerator>();
        services.AddHttpClient("ollama", client => client.Timeout = TimeSpan.FromMinutes(2));
        services.AddScoped(provider => new OllamaClient(
            provider.GetRequiredService<IHttpClientFactory>().CreateClient("ollama"),
            ai));
        if (ai.UsesOllama)
        {
            services.AddScoped<IAiTaggingService, OllamaAiTaggingService>();
            services.AddScoped<IOutfitGenerator, OllamaOutfitGenerator>();
        }
        else
        {
            services.AddScoped<IAiTaggingService>(provider => provider.GetRequiredService<HeuristicAiTaggingService>());
            services.AddScoped<IOutfitGenerator>(provider => provider.GetRequiredService<RuleOutfitGenerator>());
        }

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
        services.AddScoped<OutfitService>();
        services.AddScoped<CalendarService>();
        services.AddScoped<CommunityService>();
        services.AddScoped<BillingService>();
        services.AddScoped<AccountService>();

        if (registerScanHostedService)
        {
            services.AddHostedService<ScanProcessingHostedService>();
        }

        return services;
    }
}
