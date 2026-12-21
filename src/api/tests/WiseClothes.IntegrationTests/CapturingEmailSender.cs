using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using WiseClothes.Application;

namespace WiseClothes.IntegrationTests;

/// <summary>
/// Test email sender that records messages instead of delivering them, so
/// tests can follow verification/reset links exactly as a user would.
/// </summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _messages = new ConcurrentQueue<EmailMessage>();

    /// <summary>All captured messages, oldest first.</summary>
    public IReadOnlyList<EmailMessage> Messages => _messages.ToList();

    /// <summary>Sends one email by capturing it.</summary>
    /// <param name="message">The email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _messages.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>Waits briefly for the latest email to an address and extracts its token query value.</summary>
    /// <param name="to">Recipient address.</param>
    /// <returns>The token, or null when no matching email arrived.</returns>
    public async Task<string?> LastTokenForAsync(string to)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            string? token = _messages
                .Where(m => string.Equals(m.To, to, StringComparison.OrdinalIgnoreCase))
                .Select(m => Regex.Match(m.TextBody, "token=([A-Za-z0-9_-]+)"))
                .Where(m => m.Success)
                .Select(m => m.Groups[1].Value)
                .LastOrDefault();
            if (token is not null)
            {
                return token;
            }

            await Task.Delay(100);
        }

        return null;
    }
}
