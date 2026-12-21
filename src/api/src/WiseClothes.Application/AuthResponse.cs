
namespace WiseClothes.Application;

/// <summary>Token pair returned by auth endpoints.</summary>
/// <param name="AccessToken">Short-lived JWT (15 minutes).</param>
/// <param name="RefreshToken">Rotating refresh token.</param>
/// <param name="ExpiresAtUtc">Access token expiry (UTC).</param>
/// <param name="User">The authenticated profile.</param>
public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc,
    UserProfile User);
