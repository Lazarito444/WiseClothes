using Microsoft.Extensions.Logging;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Placeholder push sender: logs notifications instead of delivering them
/// until an FCM/APNs adapter with device tokens exists.
/// </summary>
public sealed class LoggingPushSender : IPushSender
{
    private readonly ILogger<LoggingPushSender> _logger;

    /// <summary>Creates the logging push sender.</summary>
    /// <param name="logger">Logger.</param>
    public LoggingPushSender(ILogger<LoggingPushSender> logger)
    {
        _logger = logger;
    }

    /// <summary>Logs the notification.</summary>
    /// <param name="userId">Target user.</param>
    /// <param name="title">Title.</param>
    /// <param name="body">Body.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task SendAsync(Guid userId, string title, string body, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("PUSH (dev, not delivered) to {UserId}: {Title} - {Body}", userId, title, body);
        return Task.CompletedTask;
    }
}
