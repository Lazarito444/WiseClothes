using Microsoft.Extensions.Logging;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// Development email sender: writes each message to the log instead of
/// delivering it (no SMTP account needed). Links in the body are usable for
/// local testing.
/// </summary>
public sealed class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    /// <summary>Creates the logging sender.</summary>
    /// <param name="logger">Logger.</param>
    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    /// <summary>Sends one email by logging it.</summary>
    /// <param name="message">The email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "EMAIL (dev, not delivered) to {To}: {Subject}\n{Body}",
            message.To,
            message.Subject,
            message.TextBody);
        return Task.CompletedTask;
    }
}
