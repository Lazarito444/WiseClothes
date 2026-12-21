using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WiseClothes.Application;
using WiseClothes.Infrastructure;

namespace WiseClothes.IntegrationTests;

/// <summary>Test web-host factory: SQLite database + temp storage per run.</summary>
public sealed class WiseClothesApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Stripe webhook secret used by the webhook integration test.</summary>
    public const string WebhookSecret = "whsec_integration_test_secret";

    /// <summary>Creates the factory and configures the Stripe webhook secret via environment.</summary>
    public WiseClothesApiFactory()
    {
        Environment.SetEnvironmentVariable("Stripe__WebhookSecret", WebhookSecret);
    }

    /// <summary>Gets the unique SQLite file for this factory run.</summary>
    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), "wiseclothes-tests-" + Guid.NewGuid().ToString("N") + ".db");

    /// <summary>Gets the unique storage root for this factory run.</summary>
    public string StorageRoot { get; } = Path.Combine(Path.GetTempPath(), "wiseclothes-uploads-" + Guid.NewGuid().ToString("N"));

    /// <summary>Gets the capturing email sender tests inspect.</summary>
    public CapturingEmailSender EmailSender { get; } = new CapturingEmailSender();

    /// <summary>Configures the test host.</summary>
    /// <param name="builder">Web host builder.</param>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        Dictionary<string, string?> settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = "Data Source=" + DatabasePath,
            ["Database:Provider"] = "Sqlite",
            ["Jwt:SigningKey"] = "wiseclothes-integration-test-signing-key-32",
            ["Storage:RootPath"] = StorageRoot,
            ["Billing:DevActivationEnabled"] = "true",
        };
        builder.ConfigureAppConfiguration((context, config) => config.AddInMemoryCollection(settings));
        builder.ConfigureServices(services =>
        {
            List<ServiceDescriptor> toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<WiseClothesDbContext>)
                    || d.ServiceType == typeof(WiseClothesDbContext)
                    || d.ServiceType == typeof(IAppDbContext)
                    || d.ServiceType.FullName?.Contains("DbContextOptions", StringComparison.Ordinal) == true)
                .ToList();
            foreach (ServiceDescriptor descriptor in toRemove)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<WiseClothesDbContext>(options => options.UseSqlite("Data Source=" + DatabasePath));
            services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<WiseClothesDbContext>());
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);
        });
    }
}
