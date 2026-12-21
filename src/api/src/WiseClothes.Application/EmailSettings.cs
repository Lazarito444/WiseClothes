namespace WiseClothes.Application;

/// <summary>Email configuration supplied by the host composition root.</summary>
/// <param name="Provider">Log (default, dev) or Smtp.</param>
/// <param name="FromAddress">Sender address.</param>
/// <param name="FromName">Sender display name.</param>
/// <param name="SmtpHost">SMTP host (Smtp only).</param>
/// <param name="SmtpPort">SMTP port (Smtp only).</param>
/// <param name="SmtpUser">SMTP user (Smtp only).</param>
/// <param name="SmtpPassword">SMTP password (Smtp only).</param>
public sealed record EmailSettings(
    string Provider,
    string FromAddress,
    string FromName,
    string? SmtpHost = null,
    int SmtpPort = 587,
    string? SmtpUser = null,
    string? SmtpPassword = null);
