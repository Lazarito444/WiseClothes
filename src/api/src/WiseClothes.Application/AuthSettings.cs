namespace WiseClothes.Application;

/// <summary>Auth configuration supplied by the host composition root.</summary>
/// <param name="RequireInviteCode">Whether registration needs an invite code (invite beta).</param>
/// <param name="DevActivationEnabled">Whether the Development-only Premium activation endpoint works.</param>
/// <param name="RequireVerifiedEmail">Whether sign-in requires a verified email address (off until email delivery is configured).</param>
/// <param name="AppBaseUrl">Web app base URL used in emailed links.</param>
public sealed record AuthSettings(
    bool RequireInviteCode,
    bool DevActivationEnabled,
    bool RequireVerifiedEmail = false,
    string AppBaseUrl = "http://localhost:4200");
