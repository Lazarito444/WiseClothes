using System.Net;
using System.Net.Mail;
using WiseClothes.Application;

namespace WiseClothes.Infrastructure;

/// <summary>
/// SMTP transactional email adapter (works with any SMTP relay:
/// SendGrid, SES SMTP, Resend SMTP, Postmark...). Credentials come from
/// configuration/env, never source.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;

    /// <summary>Creates the SMTP sender.</summary>
    /// <param name="settings">Email settings.</param>
    public SmtpEmailSender(EmailSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Sends one email over SMTP with a 15-second timeout.</summary>
    /// <param name="message">The email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the send.</returns>
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        using (MailMessage mail = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromName),
            Subject = message.Subject,
            Body = message.TextBody,
            IsBodyHtml = false,
        })
        using (SmtpClient client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            EnableSsl = true,
            Timeout = 15000,
        })
        {
            mail.To.Add(message.To);
            if (!string.IsNullOrWhiteSpace(_settings.SmtpUser))
            {
                client.Credentials = new NetworkCredential(_settings.SmtpUser, _settings.SmtpPassword);
            }

            await client.SendMailAsync(mail, cancellationToken).ConfigureAwait(false);
        }
    }
}
