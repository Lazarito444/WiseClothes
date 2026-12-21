namespace WiseClothes.Application;

/// <summary>
/// Transactional email port. Dev uses a logging sender; production uses
/// SMTP today (SendGrid/SES/Resend are drop-in adapters behind this port).
/// </summary>
public interface IEmailSender
{
    /// <summary>Sends one email.</summary>
    /// <param name="message">The email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the send.</returns>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
