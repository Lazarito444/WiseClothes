using WiseClothes.Domain;

namespace WiseClothes.Application;

/// <summary>
/// Builds the verification and password-reset emails in the user's locale
/// (en-US, es-LatAm, pt-BR) with a link back to the web app. The API itself
/// stays language-neutral; this is the email counterpart of client i18n.
/// </summary>
public static class AccountEmails
{
    /// <summary>Builds the email-verification message.</summary>
    /// <param name="user">Recipient.</param>
    /// <param name="token">Plaintext token for the link.</param>
    /// <param name="appBaseUrl">Web app base URL.</param>
    /// <returns>The email.</returns>
    public static EmailMessage Verification(User user, string token, string appBaseUrl)
    {
        string link = Link(appBaseUrl, "verify-email", token);
        (string subject, string body) = Text(
            user.Locale,
            "Verify your WiseClothes email / Confirma tu correo / Confirme seu e-mail",
            "Verify your WiseClothes email",
            "Confirm your email to finish setting up WiseClothes (link valid 24 hours):",
            "Confirma tu correo para terminar de configurar WiseClothes (enlace válido 24 horas):",
            "Confirme seu e-mail para concluir a configuração do WiseClothes (link válido por 24 horas):",
            link);
        return new EmailMessage(user.Email, subject, body);
    }

    /// <summary>Builds the password-reset message.</summary>
    /// <param name="user">Recipient.</param>
    /// <param name="token">Plaintext token for the link.</param>
    /// <param name="appBaseUrl">Web app base URL.</param>
    /// <returns>The email.</returns>
    public static EmailMessage PasswordReset(User user, string token, string appBaseUrl)
    {
        string link = Link(appBaseUrl, "reset-password", token);
        (string subject, string body) = Text(
            user.Locale,
            "Reset your WiseClothes password / Restablece tu contraseña / Redefina sua senha",
            "Reset your WiseClothes password",
            "Someone asked to reset your password (link valid 1 hour). If it was not you, ignore this email:",
            "Alguien pidió restablecer tu contraseña (enlace válido 1 hora). Si no fuiste tú, ignora este correo:",
            "Alguém pediu para redefinir sua senha (link válido por 1 hora). Se não foi você, ignore este e-mail:",
            link);
        return new EmailMessage(user.Email, subject, body);
    }

    private static (string Subject, string Body) Text(
        string locale,
        string neutralSubject,
        string enSubject,
        string enBody,
        string esBody,
        string ptBody,
        string link)
    {
        string normalized = AuthService.NormalizeLocale(locale) ?? "en-US";
        return normalized switch
        {
            "es" => (neutralSubject, esBody + "\n\n" + link),
            "pt-BR" => (neutralSubject, ptBody + "\n\n" + link),
            _ => (enSubject, enBody + "\n\n" + link),
        };
    }

    private static string Link(string appBaseUrl, string route, string token)
    {
        string baseUrl = string.IsNullOrWhiteSpace(appBaseUrl) ? "http://localhost:4200" : appBaseUrl.TrimEnd('/');
        return $"{baseUrl}/{route}?token={Uri.EscapeDataString(token)}";
    }
}
