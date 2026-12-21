using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Background scan processor: polls the ScanJobs table (the v1 queue) and
/// tags photos until none are pending. Hosted by both the API and the
/// standalone Worker.
/// </summary>
public sealed class ScanProcessingHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ScanProcessingHostedService> _logger;

    /// <summary>Creates the hosted service.</summary>
    /// <param name="scopes">Scope factory (fresh DbContext per batch).</param>
    /// <param name="logger">Logger.</param>
    public ScanProcessingHostedService(IServiceScopeFactory scopes, ILogger<ScanProcessingHostedService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    /// <summary>Runs the polling loop until shutdown.</summary>
    /// <param name="stoppingToken">Cancellation token.</param>
    /// <returns>A task representing the loop.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            bool processed = false;
            try
            {
                using (IServiceScope scope = _scopes.CreateScope())
                {
                    ScanProcessingService processor = scope.ServiceProvider.GetRequiredService<ScanProcessingService>();
                    processed = await processor.ProcessNextAsync(stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scan polling loop failed; retrying shortly.");
            }

            if (!processed)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
